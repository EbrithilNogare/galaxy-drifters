using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The four forms of the Account screen: a warning above the fields (Delete), a label beside each field, the message under them (the page's note, dim, while there is none),
    /// one action button and Back. Enter in any field does the action; after every action the password fields are emptied. The action and the fields are off while a request runs; Back stays on.
    /// The lowest phone panel (295 art pixels) holds the longest form, three fields, without the title.</summary>
    public sealed partial class AccountScreen
    {
        const string NoRecovery = "There is no email: a forgotten password cannot be recovered.";
        const string CannotUndo = "Deleting the account cannot be undone. Its nickname stays taken.";

        UiInput nicknameInput;
        PageForm page;   // the web page's or Android's own fields over these; null elsewhere

        void SignInForm() => Form("Sign in", null, NoRecovery, "Sign in", f => account.SignIn(f[0], f[1]),
            AccountField.Nickname, AccountField.Password("Password"));

        void NewAccountForm() => Form("New account", null, NoRecovery, "Create account", f => account.Create(f[0], f[1], f[2]),
            AccountField.Nickname, AccountField.NewPassword("Password"), AccountField.Again("Password again"));

        void ChangeForm() => Form("Change password", null, null, "Change password", f => account.ChangePassword(f[0], f[1], f[2]),
            AccountField.Password("Current password"), AccountField.NewPassword("New password"), AccountField.Again("New again"));

        void DeleteForm() => Form("Delete account", CannotUndo, null, "Delete account", f => account.Delete(f[0]),
            AccountField.Password("Password"));

        /// <summary>Lays a form out in a column in the middle, right under the top; the title only when there is room for it (a low screen leaves it out: the action button names the form).</summary>
        void Form(string title, string warning, string pageNote, string action, Action<string[]> act, params AccountField[] rows)
        {
            int labelW = UiFont.WidthUnits("CURRENT PASSWORD", z) + 8 * z, fieldW = big ? 440 : 220, gap = 8 * z;
            int total = labelW + gap + fieldW, x0 = (w - total) / 2, fx = x0 + labelW + gap, line = 11 * z, step = fh + 3 * z;
            var warn = AccountRules.Wrap(warning, Chars(w - 16), 2);
            int titleH = 14 + 8 * z;
            int needed = (warn.Length > 0 ? warn.Length * line + 3 * z : 0) + rows.Length * step + 2 * z + MessageHeight + 4 * z + fh;
            var withTitle = needed + titleH <= h;
            int y = Top(needed + (withTitle ? titleH : 0));
            if (withTitle) { Kit.Text(root, title, x0, y, Palette.Text, 2); y += titleH; }
            foreach (var l in warn) { Kit.Text(root, l, w / 2f, y, Palette.Bad, z, .5f); y += line; }
            if (warn.Length > 0) y += 3 * z;
            var fields = new UiInput[rows.Length];
            for (var i = 0; i < rows.Length; i++)
            {
                Kit.Text(root, rows[i].Label, x0, y + (fh - 7 * z) / 2f, Palette.Dim, z);
                var nick = !rows[i].Secret;
                var input = UiInput.Make(root, fx, y, fieldW, fh, z, nick ? UiInputKind.Text : UiInputKind.Password, rows[i].Most, nick ? AccountRules.NicknameChar : null);
                if (nick)
                {
                    input.Text = account.TypedNickname;
                    input.Field.onValueChanged.AddListener(s => account.TypedNickname = s);   // a resize makes the screen again: the nickname stays
                    nicknameInput = input;
                }
                fields[i] = input;
                inputs.Add(input);
                y += step;
            }
            y += 2 * z;
            note = pageNote;
            MessageAt(w / 2, y, w - 16);
            y += MessageHeight + 4 * z;
            void Submit()
            {
                if (account.Busy) return;
                var values = new string[fields.Length];
                for (var i = 0; i < fields.Length; i++) values[i] = page != null ? page.Value(i) : fields[i].Text;
                act(values);
                foreach (var f in fields) if (f && f != nicknameInput) f.Text = "";   // a password is never kept on the screen, whatever the answer
            }
            foreach (var f in fields) f.Submitted += Submit;
            var bw = ButtonWidth(action);
            var send = Button(fx, y, bw, action, () => { if (page != null) page.Send(); else Submit(); });
            Button(fx + bw + gap, y, ButtonWidth("Back"), "Back", () => account.Show(AccountPage.Home), false);
            page = PageForm.Open(AccountFields.Page(title, action, nicknameInput ? null : SessionStore.Nickname, rows), fields, rows, send, z, !big, Submit);
            UiLift.On(root, () => page != null ? page.Typing : TypedIn(fields), (RectTransform)send.transform);
            if (page != null) return;
            if (!big && Application.isPlaying) foreach (var f in fields) if (f.Text.Length == 0) { f.Focus(); break; }   // the keyboard is there on a desktop; a phone opens its own keyboard only on a tap
        }

        /// <summary>The field of these that has the keyboard, or null.</summary>
        internal static RectTransform TypedIn(IReadOnlyList<UiInput> fields)
        {
            foreach (var f in fields) if (f && f.Field.isFocused) return (RectTransform)f.transform;
            return null;
        }

        const string RestoreKey = "Restore older copy";

        /// <summary>The confirm page of Restore older copy: the older copy's date and level against the game's, what the swap does, Restore and Back.</summary>
        void RestoreForm()
        {
            int line = 11 * z, total = 14 + 8 * z + 3 * line + 8 * z + fh;
            int y = Top(total), x = w / 2;
            Kit.Text(root, RestoreKey, x, y, Palette.Text, 2, .5f);
            y += 14 + 8 * z;
            if (!account.OlderCopy(out var when, out var level))
            {
                Kit.Text(root, "There is no older copy on this device.", x, y, Palette.Dim, z, .5f);
                y += 3 * line + 8 * z;
                Button(x - ButtonWidth("Back") / 2, y, ButtonWidth("Back"), "Back", () => account.Show(AccountPage.Home), false);
                return;
            }
            Kit.Text(root, "Older copy: " + when + ", level " + level, x, y, Palette.White, z, .5f);
            y += line;
            foreach (var l in AccountRules.Wrap("Restore swaps them: the game you play now becomes the older copy.", Chars(w - 16), 2)) { Kit.Text(root, l, x, y, Palette.Dim, z, .5f); y += line; }
            y += 8 * z;
            int bw = ButtonWidth("Restore"), back = ButtonWidth("Back"), gap = 8 * z;
            Button(x - (bw + gap + back) / 2, y, bw, "Restore", account.Restore);
            Button(x - (bw + gap + back) / 2 + bw + gap, y, back, "Back", () => account.Show(AccountPage.Home), false);
        }

        int Chars(int width) => Math.Max(8, (width + z) / (UiFont.Advance * z));
    }
}
