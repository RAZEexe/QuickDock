using System;
using Velopack;

namespace QuickDock;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Ilovaning eng birinchi qatorida turishi kerak
        VelopackApp.Build().Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
