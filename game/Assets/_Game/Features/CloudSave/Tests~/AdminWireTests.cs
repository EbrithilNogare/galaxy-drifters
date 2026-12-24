using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>The admin menu's bodies and answers (server/src/admin.ts), and the role in a sign-in and in GET /auth/me.</summary>
    public class AdminWireTests
    {
        const string Tok = "s1.abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQ";   // the server's shape; not a real token

        static string Row(int id, string nickname, string role = "player", string disabled = "null", string deleted = "null") =>
            $"{{\"userId\":{id},\"nickname\":\"{nickname}\",\"role\":\"{role}\",\"created\":1800000000000,\"disabled\":{disabled},\"deactivated\":{deleted}}}";

        static string List(string rows, int page = 1, long total = 1) => $"{{\"players\":[{rows}],\"page\":{page},\"pageSize\":20,\"total\":{total}}}";

        static AdminPlayer Anna(string role = "player") => new AdminPlayer(7, "Anna", role, 1, 0, 0);

        [Test]
        public void BodiesHoldWhatTheServerReads()
        {
            Assert.That(AdminWire.ListBody("an\"n", 2), Is.EqualTo("{\"search\":\"an\\\"n\",\"page\":2}"));
            Assert.That(AdminWire.ListBody(null, 1), Is.EqualTo("{\"search\":\"\",\"page\":1}"));
            Assert.That(AdminWire.PlayerBody(7), Is.EqualTo("{\"userId\":7}"));
            Assert.That(AdminWire.PasswordBody(7, "p\\w d"), Is.EqualTo("{\"userId\":7,\"newPassword\":\"p\\\\w d\"}"));
        }

        [Test]
        public void AnEditSendsOnlyWhatChanged()
        {
            Assert.That(AdminWire.EditBody(Anna(), "Anne", "player"), Is.EqualTo("{\"userId\":7,\"nickname\":\"Anne\"}"));
            Assert.That(AdminWire.EditBody(Anna(), "Anna", "admin"), Is.EqualTo("{\"userId\":7,\"role\":\"admin\"}"));
            Assert.That(AdminWire.EditBody(Anna(), "Anne", "admin"), Is.EqualTo("{\"userId\":7,\"nickname\":\"Anne\",\"role\":\"admin\"}"));
        }

        [Test]
        public void ChecksBeforeSending()
        {
            Assert.That(AdminWire.EditProblem(Anna(), "Anna", "player"), Is.EqualTo(AdminWire.NothingToChange));
            Assert.That(AdminWire.EditProblem(Anna(), "a b", "player"), Is.EqualTo(AccountRules.BadNickname));
            Assert.That(AdminWire.EditProblem(Anna(), "anna", "player"), Is.Null, "another case is another spelling");
            Assert.That(AdminWire.EditProblem(Anna(), "Anna", "admin"), Is.Null);
            Assert.That(AdminWire.PasswordProblem("abc", "abc"), Is.EqualTo(AccountRules.BadPassword));
            Assert.That(AdminWire.PasswordProblem("abcd", "abce"), Is.EqualTo(AccountRules.Differ));
            Assert.That(AdminWire.PasswordProblem("abcd", "abcd"), Is.Null);
        }

        [Test]
        public void TheQuestionNamesEveryChange()
        {
            Assert.That(AdminWire.EditQuestion(Anna(), "Anne", "player"), Is.EqualTo("Rename Anna to Anne? The player signs in with the new name."));
            Assert.That(AdminWire.EditQuestion(Anna(), "Anna", "admin"), Is.EqualTo("Make Anna an admin? The player is signed out everywhere."));
            Assert.That(AdminWire.EditQuestion(Anna("admin"), "Anne", "player"), Does.Contain("Rename Anna to Anne?").And.Contain("Make Anna a player?"));
        }

        [Test]
        public void AListIsReadWithItsMarksAndPages()
        {
            Assert.That(AdminWire.TryParseList(List(Row(1, "a") + "," + Row(2, "b", "admin") + "," + Row(3, "c", "admin", "1800000000001") + "," + Row(4, "d", "player", "5", "6") + "," + Row(5, "e", "helper"), 2, 41), out var list), Is.True);
            Assert.That((list.Page, list.Pages, list.Total), Is.EqualTo((2, 3, 41L)));
            var marks = new System.Collections.Generic.List<string>();
            foreach (var p in list.Players) marks.Add(p.Mark);
            Assert.That(marks, Is.EqualTo(new[] { "", "admin", "disabled", "deleted", "helper" }), "a role this game does not know yet is shown as it is");
            Assert.That(list.Players[2].Disabled, Is.EqualTo(1800000000001L));
            Assert.That(AdminWire.TryParseList(List("", 1, 0), out var none), Is.True);
            Assert.That((none.Players.Count, none.Pages), Is.EqualTo((0, 1)));
        }

        [Test]
        public void AFullPageOfTheLongestNicknamesIsRead()
        {
            var rows = new string[20];
            for (var i = 0; i < rows.Length; i++) rows[i] = Row(2147483600 + i, new string('W', 32), "player", "1800000000001", "1800000000001");
            Assert.That(AdminWire.TryParseList(List(string.Join(",", rows)), out var list), Is.True);
            Assert.That(list.Players.Count, Is.EqualTo(20));
        }

        [TestCase("")] [TestCase(null)] [TestCase("{}")] [TestCase("{\"players\":{},\"page\":1,\"pageSize\":20,\"total\":0}")] [TestCase("{\"players\":[],\"page\":1,\"pageSize\":0,\"total\":0}")]
        [TestCase("{\"players\":[3],\"page\":1,\"pageSize\":20,\"total\":1}")] [TestCase("{\"players\":[],\"page\":0,\"pageSize\":20,\"total\":0}")]
        public void BrokenListsAreRefused(string body) => Assert.That(AdminWire.TryParseList(body, out _), Is.False);

        [Test]
        public void ARowWithoutItsDisabledTimeOrWithABadNumberIsRefused()
        {
            Assert.That(AdminWire.TryParseList(List(Row(1, "a").Replace(",\"disabled\":null", "")), out _), Is.False);
            Assert.That(AdminWire.TryParseList(List(Row(1, "a", "player", "true")), out _), Is.False);
            Assert.That(AdminWire.TryParseList(List(Row(0, "a")), out _), Is.False);
            Assert.That(AdminWire.TryParseList(List(Row(1, "a b")), out _), Is.False);
        }

        [Test]
        public void AChangedPlayerTakesItsPlaceInTheList()
        {
            Assert.That(AdminWire.TryParseList(List(Row(1, "a") + "," + Row(2, "b"), 1, 2), out var list), Is.True);
            Assert.That(AdminWire.TryParsePlayer("{\"player\":" + Row(2, "bee", "admin") + "}", out var bee), Is.True);
            var now = list.With(bee);
            Assert.That((now.Players[0].Nickname, now.Players[1].Nickname, now.Players[1].Role, now.Total), Is.EqualTo(("a", "bee", "admin", 2L)));
            Assert.That(AdminWire.TryParsePlayer("{\"ok\":true}", out _), Is.False);
        }

        [Test]
        public void OnlyTheAnswerNotAnAdminTakesTheMenusAway()
        {
            Assert.That(AdminWire.RoleLost(403, "{\"error\":\"not_admin\",\"message\":\"Only an admin may do this.\"}"), Is.True);
            Assert.That(AdminWire.RoleLost(403, ""), Is.True, "any other refusal too");
            Assert.That(AdminWire.RoleLost(403, "{\"error\":\"own_account\",\"message\":\"x\"}"), Is.False);
            Assert.That(AdminWire.RoleLost(404, "{\"error\":\"no_player\"}"), Is.False);
        }

        static string SignIn(string role) => "{\"token\":\"" + Tok + "\",\"userId\":7,\"nickname\":\"Anna\"," + role + "\"expires\":1807776000000,\"save\":null,\"adopted\":false}";

        [TestCase("\"role\":\"admin\",", "admin")] [TestCase("\"role\":\"player\",", "player")] [TestCase("\"role\":\"helper\",", "helper")]
        [TestCase("", "player")] [TestCase("\"role\":true,", "player")] [TestCase("\"role\":\"Admin\",", "player")] [TestCase("\"role\":\"\",", "player")]
        public void ASignInBringsTheRole(string sent, string role)
        {
            Assert.That(AccountWire.TryParseSignedIn(SignIn(sent), out var s), Is.True);
            Assert.That(s.Role, Is.EqualTo(role));
        }

        [Test]
        public void WhoAmIBringsTheNicknameAndTheRole()
        {
            Assert.That(AccountWire.TryParseMe("{\"userId\":7,\"nickname\":\"Anne\",\"role\":\"admin\",\"created\":1,\"save\":null}", out var id, out var nickname, out var role), Is.True);
            Assert.That((id, nickname, role), Is.EqualTo((7L, "Anne", "admin")));
            Assert.That(AccountWire.TryParseMe("{\"nickname\":\"Anne\",\"role\":\"admin\"}", out _, out _, out _), Is.False);
            Assert.That(AccountWire.TryParseMe("<html>", out _, out _, out role), Is.False);
            Assert.That(role, Is.EqualTo("player"));
        }
    }
}
