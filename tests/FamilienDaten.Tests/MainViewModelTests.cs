using FamilienDaten.Core.Models;
using FamilienDaten.Core.Storage;
using FamilienDaten.Core.ViewModels;

namespace FamilienDaten.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    private TempDir _dir = null!;
    private FakeUi _ui = null!;
    private JsonFamilyStore _store = null!;
    private MainViewModel _vm = null!;
    private int _changes;

    [TestInitialize]
    public void Init()
    {
        _dir = new TempDir();
        _ui = new FakeUi();
        _store = new JsonFamilyStore(_dir.Path, new FakeProtector());
        _vm = new MainViewModel(DefaultData.Create(), _store, _ui);
        _vm.DataChanged += (_, _) => _changes++;
    }

    [TestCleanup]
    public void Cleanup() => _dir.Dispose();

    [TestMethod]
    public void EveryArea_HasOneEntryPerMember_InColumnOrder()
    {
        foreach (var area in _vm.Areas)
            CollectionAssert.AreEqual(_vm.Members.ToArray(), area.Entries.Select(e => e.Member).ToArray());
    }

    [TestMethod]
    public void AddArea_UsesTypedName_AndClearsInput()
    {
        _vm.NewAreaName = "  Versicherung ";
        _vm.AddAreaCommand.Execute(null);

        var added = _vm.Areas[^1];
        Assert.AreEqual("Versicherung", added.Name);
        Assert.AreEqual(4, added.Entries.Count);
        Assert.AreEqual("", _vm.NewAreaName);
        Assert.AreEqual(1, _changes);
        Assert.IsFalse(added.CanMoveDown);
        Assert.IsTrue(_vm.Areas[^2].CanMoveDown);
    }

    [TestMethod]
    public void AddArea_WithoutName_UsesPlaceholder_AndOpensRename()
    {
        var area = _vm.AddArea();
        Assert.AreEqual("Neuer Bereich", area.Name);
        Assert.IsTrue(area.IsEditingName);
    }

    [TestMethod]
    public void EndEditName_TrimsAndRejectsEmptyName()
    {
        var area = _vm.Areas[0];
        area.IsEditingName = true;
        area.Name = "   ";
        area.EndEditName();
        Assert.AreEqual("Unbenannt", area.Name);
        Assert.IsFalse(area.IsEditingName);

        area.Name = "  Bank 2 ";
        area.EndEditName();
        Assert.AreEqual("Bank 2", area.Name);
    }

    [TestMethod]
    public void MoveArea_ReordersAndUpdatesFlags_IgnoresEdges()
    {
        var first = _vm.Areas[0];
        var second = _vm.Areas[1];

        _vm.MoveAreaUpCommand.Execute(first); // Rand: nichts passiert
        Assert.AreEqual(0, _changes);

        _vm.MoveAreaDownCommand.Execute(first);
        Assert.AreSame(second, _vm.Areas[0]);
        Assert.AreSame(first, _vm.Areas[1]);
        Assert.IsFalse(second.CanMoveUp);
        Assert.IsTrue(first.CanMoveUp);
        Assert.AreEqual(1, _changes);
    }

    [TestMethod]
    public void RemoveArea_OnlyAfterConfirmation()
    {
        var area = _vm.Areas[0];
        var count = _vm.Areas.Count;

        _ui.ConfirmResult = false;
        _vm.RemoveAreaCommand.Execute(area);
        Assert.AreEqual(count, _vm.Areas.Count);

        _ui.ConfirmResult = true;
        _vm.RemoveAreaCommand.Execute(area);
        Assert.AreEqual(count - 1, _vm.Areas.Count);
        Assert.IsFalse(_vm.Areas[0].CanMoveUp);
        Assert.AreEqual(2, _ui.ConfirmCount);
        Assert.AreEqual(1, _changes);
    }

    [TestMethod]
    public void EditingValues_RaisesChange_AndEndsUpInModel()
    {
        var entry = _vm.Areas[2].Entries[3];
        entry.Login = "emilia@example.org";
        entry.Password = "pw";
        _vm.Members[3].Name = "Emi";
        _vm.Areas[2].Name = "Schule";

        Assert.AreEqual(4, _changes);
        var model = _vm.ToModel();
        Assert.AreEqual("Emi", model.Members[3].Name);
        Assert.AreEqual("Schule", model.Areas[2].Name);
        Assert.AreEqual("pw", model.Areas[2].Entries[_vm.Members[3].Id].Password);
    }

    [TestMethod]
    public void ShowingPassword_IsNotAChangeToSave()
    {
        var entry = _vm.Areas[0].Entries[0];
        entry.TogglePasswordCommand.Execute(null);

        Assert.IsTrue(entry.IsPasswordVisible);
        Assert.AreEqual(0, _changes);
    }

    [TestMethod]
    public void ExistingNotes_AreKeptWhenSaving_EvenThoughHidden()
    {
        var data = DefaultData.Create();
        var memberId = data.Members[0].Id;
        data.Areas[0].Entries[memberId] = new Entry { Login = "x", Notes = "alte Notiz" };
        var vm = new MainViewModel(data, _store, _ui);

        vm.Areas[0].Entries[0].Login = "y";

        var saved = vm.ToModel().Areas[0].Entries[memberId];
        Assert.AreEqual("alte Notiz", saved.Notes);
        Assert.AreEqual("y", saved.Login);
    }

    [TestMethod]
    public void CopyPassword_GoesToClipboard_ButNotWhenEmpty()
    {
        var entry = _vm.Areas[0].Entries[0];
        entry.CopyPasswordCommand.Execute(null);
        Assert.IsEmpty(_ui.Copied);

        entry.Password = "abc";
        entry.CopyPasswordCommand.Execute(null);
        CollectionAssert.AreEqual(new[] { "abc" }, _ui.Copied);
    }

    [TestMethod]
    public void ChangeAvatar_ImportsPickedImage_AndRemoveClearsIt()
    {
        Directory.CreateDirectory(_dir.Path);
        _ui.ImageToPick = Path.Combine(_dir.Path, "foto.jpg");
        File.WriteAllBytes(_ui.ImageToPick, [1]);
        var member = _vm.Members[1];

        _vm.ChangeAvatarCommand.Execute(member);
        Assert.IsTrue(member.HasAvatar);
        var path = member.AvatarPath!;

        _vm.RemoveAvatarCommand.Execute(member);
        Assert.IsFalse(member.HasAvatar);
        Assert.IsFalse(File.Exists(path));
        Assert.AreEqual(2, _changes);
    }

    [TestMethod]
    public void WholeCycle_SaveThroughStoreAndReload()
    {
        _vm.Areas[0].Entries[0].Login = "A1";
        _vm.MoveArea(_vm.Areas[0], +1);
        _store.Save(_vm.ToModel());

        var reloaded = new MainViewModel(_store.Load(), _store, _ui);
        Assert.AreEqual("A1", reloaded.Areas[1].Entries[0].Login);
    }
}
