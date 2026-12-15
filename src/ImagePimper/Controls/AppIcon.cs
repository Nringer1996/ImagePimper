using System.Drawing;

namespace ImagePimper.Controls
{
    internal static class AppIcon
    {
        private static Icon _icon;

        public static Icon Icon
        {
            get
            {
                if (_icon == null)
                {
                    using (var s = typeof(AppIcon).Assembly.GetManifestResourceStream("ImagePimper.ico"))
                        _icon = s != null ? new Icon(s) : SystemIcons.Application;
                }
                return _icon;
            }
        }

        public static Bitmap Large(int size) => new Icon(Icon, size, size).ToBitmap();
    }
}
