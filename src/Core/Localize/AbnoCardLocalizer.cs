using DeviceOfHermes.Resource;
using LOR_XML;

namespace DeviceOfHermes.Localize;

internal static class AbnoCardLocalizer
{
    public static void Load(string pid, string localizeDirPath)
    {
        if (!Directory.Exists(localizeDirPath))
        {
            return;
        }

        List<AbnormalityCard> data = new();

        foreach (var file in Walkdir.GetFilesRecursive(localizeDirPath))
        {
            var root = Serde.FromXmlFile<AbnormalityCardsRoot>(file);

            if (root is null)
            {
                LogWarn($"Localize AbnoCard(pid: {pid}): {Path.GetFileName(file)} is not readable");

                continue;
            }

            Log($"Localize AbnoCard(pid: {pid}): {Path.GetFileName(file)}");

            data.AddRange(root.sephirahList.FlatMap(s => s.list));
        }

        TextModel.SetAbnormalityCards(data);
    }
}
