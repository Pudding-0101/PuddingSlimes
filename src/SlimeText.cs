using System;

namespace Pudding.Slimes
{
    // Some CLRs populate static tables before OnLoad executes. Resolve the
    // preference on first use, even if a table is the first caller.
    internal static partial class SlimeText
    {
        private static bool? useEnglish;
        static partial void ReadLanguage(ref string code);

        internal static bool English
        {
            get
            {
                if(!useEnglish.HasValue)
                {
                    string code="zh_klei"; // Standalone tests have no game preferences.
                    ReadLanguage(ref code);
                    Select(code);
                }
                return useEnglish.Value;
            }
        }

        internal static void Select(string code)
        {
            var lang=(code ?? "").Trim().Split('-', '_')[0];
            useEnglish=!lang.Equals("zh",StringComparison.OrdinalIgnoreCase)
                     && !lang.Equals("zho",StringComparison.OrdinalIgnoreCase)
                     && !lang.Equals("chinese",StringComparison.OrdinalIgnoreCase);
        }

        internal static string Pick(string chinese,string english) => English ? english : chinese;
        internal static string Movie(string stem,string extension) =>
            stem+(English ? "_en" : "")+extension;
    }
}
