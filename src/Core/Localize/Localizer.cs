using DeviceOfHermes.Boot;
using DeviceOfHermes.Resource;

namespace DeviceOfHermes.Localize;

internal static class Localizer
{
    public static void Init()
    {
        TextModel.OnLoadLocalize += OnLocalize;
    }

    static void OnLocalize(string lang)
    {
        foreach (var mod in HermesPreloader.ActiveMods)
        {
            var pid = mod.invInfo.workshopInfo.uniqueId;

            if (!HermesConfigLoader.GetConfig(pid, out var conf))
            {
                continue;
            }

            if (conf.localize.AbnoCard.Trim() is string abnocard && !string.IsNullOrEmpty(abnocard))
            {
                AbnoCardLocalizer.Load(pid, Path.Combine(mod.dirInfo.FullName, string.Format(abnocard, lang)));
            }

            if (conf.localize.BookTag.Trim() is string booktag && !string.IsNullOrEmpty(booktag))
            {
                BookTagLocalizer.Load(pid, Path.Combine(mod.dirInfo.FullName, string.Format(booktag, lang)));
            }
        }

        BookTagLocalizer.LoadBuiltin(lang);
    }
}
