using System;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;

namespace PushParameters
{
    /// <summary>Adds tab "AWP" > panel "Conduit Tools" > button "Push".</summary>
    public class App : IExternalApplication
    {
        private const string TabName = "AWP";
        private const string PanelName = "Conduit Tools";

        public Result OnStartup(UIControlledApplication application)
        {
            try { application.CreateRibbonTab(TabName); }
            catch (Autodesk.Revit.Exceptions.ArgumentException) { /* tab already exists (another AWP tool) */ }

            RibbonPanel panel = application.GetRibbonPanels(TabName).FirstOrDefault(p => p.Name == PanelName)
                                ?? application.CreateRibbonPanel(TabName, PanelName);

            var data = new PushButtonData("AWP_PushParameters", "Push",
                Assembly.GetExecutingAssembly().Location, typeof(PushCommand).FullName)
            {
                ToolTip = "Push Parameters",
                LongDescription = "Select one conduit, then click Push. Its shared/project parameters and Comments " +
                                  "are copied to every conduit and conduit fitting connected to it in the same run.",
                LargeImage = MakeIcon(32),
                Image = MakeIcon(16),
            };
            panel.AddItem(data);
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application) => Result.Succeeded;

        /// <summary>Simple drawn icon: a conduit bar with an arrow pushing to the right.</summary>
        private static BitmapSource MakeIcon(int size)
        {
            double s = size;
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                var blue = new SolidColorBrush(Color.FromRgb(0x1F, 0x6F, 0xB5));
                var orange = new SolidColorBrush(Color.FromRgb(0xF2, 0x8C, 0x28));
                // conduit
                dc.DrawRoundedRectangle(blue, null, new Rect(s * 0.05, s * 0.40, s * 0.55, s * 0.20), s * 0.06, s * 0.06);
                // arrow
                var geo = new StreamGeometry();
                using (StreamGeometryContext g = geo.Open())
                {
                    g.BeginFigure(new Point(s * 0.55, s * 0.18), true, true);
                    g.LineTo(new Point(s * 0.95, s * 0.50), true, false);
                    g.LineTo(new Point(s * 0.55, s * 0.82), true, false);
                }
                geo.Freeze();
                dc.DrawGeometry(orange, null, geo);
            }
            var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            return bmp;
        }
    }
}
