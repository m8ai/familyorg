using FamilienDaten.Core.Models;
using FamilienDaten.Core.Storage;

namespace FamilienDaten.Tests;

[TestClass]
public sealed class StoreTests
{
    [TestMethod]
    public void Load_WithoutFile_ReturnsFamilyAndDefaultAreas()
    {
        using var dir = new TempDir();
        var data = new JsonFamilyStore(dir.Path, new FakeProtector()).Load();

        CollectionAssert.AreEqual(
            new[] { "Alexander", "Tatjana", "Maximilian", "Emilia" },
            data.Members.Select(m => m.Name).ToArray());
        Assert.IsTrue(data.Areas.Count > 0);
    }

    [TestMethod]
    public void SaveAndLoad_RoundTripsAllValuesAndOrder()
    {
        using var dir = new TempDir();
        var store = new JsonFamilyStore(dir.Path, new FakeProtector());
        var data = DefaultData.Create();
        var alex = data.Members[0].Id;
        data.Areas[1].Entries[alex] = new Entry { Login = "alex", Password = "geheim!ÄÖÜ", Notes = "Zeile1\nZeile2" };
        data.Areas.Reverse();

        store.Save(data);
        var loaded = store.Load();

        CollectionAssert.AreEqual(data.Areas.Select(a => a.Id).ToArray(), loaded.Areas.Select(a => a.Id).ToArray());
        var entry = loaded.Areas.Single(a => a.Id == data.Areas[^2].Id).Entries[alex];
        Assert.AreEqual("alex", entry.Login);
        Assert.AreEqual("geheim!ÄÖÜ", entry.Password);
        Assert.AreEqual("Zeile1\nZeile2", entry.Notes);
    }

    [TestMethod]
    public void Save_StoresPasswordsProtected_AndSkipsEmptyEntries()
    {
        using var dir = new TempDir();
        var store = new JsonFamilyStore(dir.Path, new FakeProtector());
        var data = DefaultData.Create();
        data.Areas[0].Entries[data.Members[0].Id] = new Entry { Password = "SuperGeheim123" };
        data.Areas[0].Entries[data.Members[1].Id] = new Entry();

        store.Save(data);
        var json = File.ReadAllText(store.FilePath);

        Assert.DoesNotContain("SuperGeheim123", json);
        Assert.Contains("ENC:", json);
        Assert.DoesNotContain(data.Members[1].Id.ToString(), json.Split("\"Areas\"")[1]);
        Assert.AreEqual("SuperGeheim123", data.Areas[0].Entries[data.Members[0].Id].Password,
            "Speichern darf das Modell im Speicher nicht verändern.");
    }

    [TestMethod]
    public void Save_ReencryptsOnlyChangedPasswords()
    {
        using var dir = new TempDir();
        var protector = new FakeProtector();
        var store = new JsonFamilyStore(dir.Path, protector);
        var data = DefaultData.Create();
        foreach (var area in data.Areas)
            foreach (var m in data.Members)
                area.Entries[m.Id] = new Entry { Password = $"pw-{area.Name}-{m.Name}" };

        store.Save(data);
        Assert.AreEqual(16, protector.ProtectCalls, "Erstes Speichern verschlüsselt alle 16 Passwörter.");

        store.Save(data);
        Assert.AreEqual(16, protector.ProtectCalls, "Unverändert: nichts neu verschlüsseln.");

        data.Areas[2].Entries[data.Members[1].Id].Password = "neu";
        store.Save(data);
        Assert.AreEqual(17, protector.ProtectCalls, "Nur das geänderte Passwort neu verschlüsseln.");

        Assert.AreEqual("neu", store.Load().Areas[2].Entries[data.Members[1].Id].Password);
    }

    [TestMethod]
    public void Load_FillsCache_SoSavingRightAfterLoadEncryptsNothing()
    {
        using var dir = new TempDir();
        var protector = new FakeProtector();
        var data = DefaultData.Create();
        data.Areas[0].Entries[data.Members[0].Id] = new Entry { Password = "a" };
        new JsonFamilyStore(dir.Path, protector).Save(data);

        var store = new JsonFamilyStore(dir.Path, protector);
        var calls = protector.ProtectCalls;
        store.Save(store.Load());
        Assert.AreEqual(calls, protector.ProtectCalls);
    }

    [TestMethod]
    public void SamePasswordInTwoCells_GetsDifferentEncryptedValues()
    {
        using var dir = new TempDir();
        var store = new JsonFamilyStore(dir.Path, new FakeProtector());
        var data = DefaultData.Create();
        data.Areas[0].Entries[data.Members[0].Id] = new Entry { Password = "gleich" };
        data.Areas[1].Entries[data.Members[0].Id] = new Entry { Password = "gleich" };

        store.Save(data);
        var json = File.ReadAllText(store.FilePath);
        var values = System.Text.RegularExpressions.Regex.Matches(json, "\"Password\": \"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();

        Assert.HasCount(2, values);
        Assert.AreNotEqual(values[0], values[1]);
    }

    [TestMethod]
    public void Save_Twice_KeepsBackupOfPreviousVersion()
    {
        using var dir = new TempDir();
        var store = new JsonFamilyStore(dir.Path, new FakeProtector());
        var data = DefaultData.Create();
        store.Save(data);
        data.Areas[0].Name = "Geändert";
        store.Save(data);

        Assert.IsTrue(File.Exists(store.BackupPath));
        Assert.DoesNotContain("Geändert", File.ReadAllText(store.BackupPath));
        Assert.Contains("Geändert", File.ReadAllText(store.FilePath));
        Assert.IsFalse(File.Exists(store.FilePath + ".tmp"));
    }

    [TestMethod]
    public void Load_WithUndecryptablePassword_ThrowsAndLeavesFileUntouched()
    {
        using var dir = new TempDir();
        var store = new JsonFamilyStore(dir.Path, new FakeProtector());
        var data = DefaultData.Create();
        data.Areas[0].Entries[data.Members[0].Id] = new Entry { Password = "x" };
        store.Save(data);
        var json = File.ReadAllText(store.FilePath).Replace("ENC:", "XXX:");
        File.WriteAllText(store.FilePath, json);

        Assert.ThrowsExactly<InvalidDataException>(() => store.Load());
        Assert.AreEqual(json, File.ReadAllText(store.FilePath));
    }

    [TestMethod]
    public void MigrateFrom_CopiesDataAndAvatarsOnce_AndKeepsOldFiles()
    {
        using var oldDir = new TempDir();
        using var newDir = new TempDir();
        var oldStore = new JsonFamilyStore(oldDir.Path, new FakeProtector());
        var data = DefaultData.Create();
        data.Areas[0].Name = "Alt";
        oldStore.Save(data);
        Directory.CreateDirectory(oldStore.AvatarDirectory);
        File.WriteAllBytes(Path.Combine(oldStore.AvatarDirectory, "a.png"), [1]);

        Assert.IsTrue(JsonFamilyStore.MigrateFrom(oldDir.Path, newDir.Path));
        var newStore = new JsonFamilyStore(newDir.Path, new FakeProtector());
        Assert.AreEqual("Alt", newStore.Load().Areas[0].Name);
        Assert.IsTrue(File.Exists(Path.Combine(newStore.AvatarDirectory, "a.png")));
        Assert.IsTrue(File.Exists(oldStore.FilePath));

        // Zweiter Start: neue Daten werden nicht überschrieben
        Assert.IsFalse(JsonFamilyStore.MigrateFrom(oldDir.Path, newDir.Path));
    }

    [TestMethod]
    public void Load_IgnoresFieldsFromOlderVersions()
    {
        using var dir = new TempDir();
        Directory.CreateDirectory(dir.Path);
        var id = Guid.NewGuid();
        File.WriteAllText(Path.Combine(dir.Path, JsonFamilyStore.FileName),
            """{"Version":1,"Members":[{"Id":"ID","Name":"A"}],"Areas":[{"Name":"X","Entries":{"ID":{"Account":"alt","Login":"l"}}}]}"""
                .Replace("ID", id.ToString()));

        var data = new JsonFamilyStore(dir.Path, new FakeProtector()).Load();
        Assert.AreEqual("l", data.Areas[0].Entries[id].Login);
    }

    [TestMethod]
    public void ImportAvatar_CopiesFile_AndDeleteRemovesIt()
    {
        using var dir = new TempDir();
        var store = new JsonFamilyStore(dir.Path, new FakeProtector());
        Directory.CreateDirectory(dir.Path);
        var source = Path.Combine(dir.Path, "bild.PNG");
        File.WriteAllBytes(source, [1, 2, 3]);

        var name = store.ImportAvatar(Guid.NewGuid(), source);
        var path = store.GetAvatarPath(name)!;

        Assert.IsTrue(File.Exists(path));
        Assert.EndsWith(".png", name);
        store.DeleteAvatar(name);
        Assert.IsFalse(File.Exists(path));
    }
}
