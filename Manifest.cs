using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Seznam Webmaster",
    Id = "PV.SeznamWebmaster",
    Author = "Patrik Volka",
    Website = "https://patrik-volka.cz",
    Version = "3.0.2",
    Description = "Integrace Seznam Webmaster: ověřovací meta tag, statistiky indexace ze Seznam Reporter API a okamžitá indexace přes protokol IndexNow.",
    Category = "SEO",
    Dependencies = new[]
    {
        "OrchardCore.Settings",
        "OrchardCore.Resources",
        "OrchardCore.Contents",
        "OrchardCore.Sitemaps",
    }
)]
