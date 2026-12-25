using System;
using GD.Features.CloudSave.Sim;
using GD.UI;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GD.Features.CloudSave.View
{
    /// <summary>The real fields of an Account form, because a password manager cannot see fields drawn by the game: on the web an HTML form over the canvas (Plugins/PageForm.jslib), in the Android app
    /// Android's own text fields over the game (Plugins/Android/PageForm.java). The game's fields stay under them: they draw the frames, hold a copy of what is typed or filled and say where the real ones lie. Elsewhere <see cref="Open"/> gives null and the game's fields do it all.
    /// A screen made again for the same form (a resize) takes the open HTML form over, with its text and its focus.</summary>
    sealed class PageForm
    {
        static PageForm current;   // whose the page's one form is
        static bool waits;         // sent, not answered: the passwords stay for the password manager until the answer

        readonly UiInput[] fields;
        readonly AccountField[] kinds;
        readonly RectTransform button;
        readonly Action submit;
        readonly float side, letters;
        readonly PagePlace[] places;
        readonly Vector3[] corners = new Vector3[4];
        int screenW, screenH, focus = -1;
        bool busy;

        PageForm(UiInput[] fields, AccountField[] kinds, UiButton button, int size, Action submit)
        {
            this.fields = fields; this.kinds = kinds; this.submit = submit;
            this.button = (RectTransform)button.transform;
            var high = ((RectTransform)fields[0].transform).rect.height;
            side = UiInput.Side * size / high; letters = UiFont.FontSize(size) / high;
            places = new PagePlace[fields.Length + 1];
        }

        /// <summary>Lays the page's form over these fields; null where there is no page. <paramref name="submit"/> runs once for each time the form is sent (Enter, a password manager, <see cref="Send"/>);
        /// <paramref name="focusFirst"/> gives the first empty field of a new form the keyboard.</summary>
        public static PageForm Open(string page, UiInput[] fields, AccountField[] kinds, UiButton button, int size, bool focusFirst, Action submit)
        {
            var opened = GD_PageFormOpen(page);
            if (opened < 0) return null;
            var form = current = new PageForm(fields, kinds, button, size, submit);
            foreach (var f in fields) f.Cover();
            if (opened == 0) form.Read();
            else
            {
                waits = false;
                form.Place();
                for (var i = 0; i < fields.Length; i++) if (fields[i].Text.Length > 0) GD_PageFormSet(i, fields[i].Text);
                if (focusFirst) for (var i = 0; i < fields.Length; i++) if (fields[i].Text.Length == 0) { GD_PageFormFocus(i); break; }
            }
            GD_PageFormBusy(0);
            return form;
        }

        /// <summary>Every frame: the HTML fields follow the game's, what was typed or filled is copied, and a sent form is handed over.</summary>
        public void Frame(bool isBusy)
        {
            if (current != this) return;
            Place();
            if (isBusy != busy) { busy = isBusy; GD_PageFormBusy(busy ? 1 : 0); }
            var look = GD_PageFormLook();
            if ((look & 2) != 0) Read();
            var now = (look >> 2) - 1;
            if (now != focus)
            {
                focus = now;
                for (var i = 0; i < fields.Length; i++) fields[i].Light(i == focus);
            }
            if ((look & 1) != 0 && !busy) { waits = true; submit(); }
            else if (waits && !busy) { waits = false; GD_PageFormEmpty(); EmptyCopies(); }   // answered, and the form is still here: the player types the passwords again
        }

        /// <summary>The game's button was pressed: the page's form is sent, and <see cref="Frame"/> hands it over.</summary>
        public void Send() { if (current == this) GD_PageFormSend(); }

        /// <summary>The field that has the keyboard, or null.</summary>
        public RectTransform Typing => focus >= 0 && focus < fields.Length ? (RectTransform)fields[focus].transform : null;

        /// <summary>The words in a field now.</summary>
        public string Value(int i) => GD_PageFormValue(i) ?? "";

        /// <summary>The screen goes: so does the HTML form, unless the screen that replaces it has taken it over.</summary>
        public void Close()
        {
            if (current != this) return;
            current = null; waits = false;
            GD_PageFormClose();
        }

        void Read() { for (var i = 0; i < fields.Length; i++) fields[i].Text = Value(i); }

        void EmptyCopies() { for (var i = 0; i < fields.Length; i++) if (kinds[i].Secret) fields[i].Text = ""; }

        void Place()
        {
            int w = Screen.width, h = Screen.height;
            var resized = w != screenW || h != screenH;
            screenW = w; screenH = h;
            for (var i = 0; i < places.Length; i++)
            {
                (i < fields.Length ? (RectTransform)fields[i].transform : button).GetWorldCorners(corners);   // the screens' canvas covers the screen: its world is the screen's pixels
                var place = PagePlace.Of(corners[0].x, corners[0].y, corners[2].x, corners[2].y, side, letters, w, h);
                if (!resized && place.Equals(places[i])) continue;
                places[i] = place;
                GD_PageFormPlace(i, place.Left, place.Top, place.Width, place.Height, place.Side, place.Letters);
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int GD_PageFormOpen(string page);
        [DllImport("__Internal")] static extern void GD_PageFormClose();
        [DllImport("__Internal")] static extern void GD_PageFormPlace(int index, float left, float top, float width, float height, float side, float letters);
        [DllImport("__Internal")] static extern int GD_PageFormLook();
        [DllImport("__Internal")] static extern string GD_PageFormValue(int index);
        [DllImport("__Internal")] static extern void GD_PageFormSet(int index, string text);
        [DllImport("__Internal")] static extern void GD_PageFormFocus(int index);
        [DllImport("__Internal")] static extern void GD_PageFormSend();
        [DllImport("__Internal")] static extern void GD_PageFormBusy(int busy);
        [DllImport("__Internal")] static extern void GD_PageFormEmpty();
#elif UNITY_ANDROID && !UNITY_EDITOR
        static readonly AndroidJavaClass Java = new AndroidJavaClass("gd.PageForm");
        static int GD_PageFormOpen(string page) => Java.CallStatic<int>("open", page);
        static void GD_PageFormClose() => Java.CallStatic("close");
        static void GD_PageFormPlace(int index, float left, float top, float width, float height, float side, float letters) => Java.CallStatic("place", index, left, top, width, height, side, letters);
        static int GD_PageFormLook() => Java.CallStatic<int>("look");
        static string GD_PageFormValue(int index) => Java.CallStatic<string>("value", index);
        static void GD_PageFormSet(int index, string text) => Java.CallStatic("set", index, text);
        static void GD_PageFormFocus(int index) => Java.CallStatic("focus", index);
        static void GD_PageFormSend() => Java.CallStatic("send");
        static void GD_PageFormBusy(int busy) => Java.CallStatic("busy", busy != 0);
        static void GD_PageFormEmpty() => Java.CallStatic("empty");
#else
        static int GD_PageFormOpen(string page) => -1;
        static void GD_PageFormClose() { }
        static void GD_PageFormPlace(int index, float left, float top, float width, float height, float side, float letters) { }
        static int GD_PageFormLook() => 0;
        static string GD_PageFormValue(int index) => "";
        static void GD_PageFormSet(int index, string text) { }
        static void GD_PageFormFocus(int index) { }
        static void GD_PageFormSend() { }
        static void GD_PageFormBusy(int busy) { }
        static void GD_PageFormEmpty() { }
#endif
    }
}
