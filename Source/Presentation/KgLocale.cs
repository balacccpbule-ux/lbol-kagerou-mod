using LBoL.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using YamlDotNet.Serialization;

namespace KagerouPrototype {
 public static class KgLocale {
  // Read the live locale so switching languages never leaves cached Chinese labels.
  public static bool English => Localization.CurrentLocale == Locale.En;
  public static bool WesternPunctuation => Localization.CurrentLocale != Locale.ZhHans && Localization.CurrentLocale != Locale.ZhHant && Localization.CurrentLocale != Locale.Ja;
  public static readonly HashSet<string> MissingTranslations = new HashSet<string>();
  static readonly Dictionary<Locale, Dictionary<string, string>> RuntimeTables = new Dictionary<Locale, Dictionary<string, string>>();
  static Dictionary<string, string> LoadRuntime(Locale locale) {
   if (RuntimeTables.TryGetValue(locale, out var table)) return table;
   var dir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
   var path = Path.Combine(dir ?? "", "Localization", "Runtime" + locale + ".yaml");
   if (!File.Exists(path)) return RuntimeTables[locale] = new Dictionary<string, string>();
   try {
    var data = new DeserializerBuilder().Build().Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
    return RuntimeTables[locale] = data ?? new Dictionary<string, string>();
   } catch (Exception) {
    return RuntimeTables[locale] = new Dictionary<string, string>();
   }
  }
  public static string Text(string chinese, string english) {
   if (string.IsNullOrEmpty(english)) return english;
   switch (Localization.CurrentLocale) {
    case Locale.ZhHans: return chinese;
    case Locale.En: return english;
    case Locale.Ko:
     if (KgLocaleKo.Rows.TryGetValue(english, out var korean)) return korean;
     MissingTranslations.Add(english); return english;
    case Locale.Ja: case Locale.ZhHant:
     if (KgLocale040.Rows.TryGetValue(english, out var row)) return Localization.CurrentLocale == Locale.Ja ? row.Japanese : row.Traditional;
     MissingTranslations.Add(english); return Localization.CurrentLocale == Locale.Ja ? english : chinese;
    default:
     if (LoadRuntime(Localization.CurrentLocale).TryGetValue(english, out var localized) && !string.IsNullOrEmpty(localized)) return localized;
     MissingTranslations.Add(english); return english;
   }
  }
  // Keep argument positions until after translation; interpolated text must not
  // become a lookup key containing live levels or damage numbers.
  public static string Format(FormattableString chinese, FormattableString english) {
   if (Localization.CurrentLocale == Locale.ZhHans) return chinese.ToString(CultureInfo.InvariantCulture);
   if (Localization.CurrentLocale == Locale.En) return english.ToString(CultureInfo.InvariantCulture);
   if (Localization.CurrentLocale == Locale.Ko) {
    if (KgLocaleKo.Rows.TryGetValue(english.Format, out var korean)) return string.Format(CultureInfo.InvariantCulture, korean, english.GetArguments());
    MissingTranslations.Add(english.Format); return english.ToString(CultureInfo.InvariantCulture);
   }
   if (Localization.CurrentLocale == Locale.Ja || Localization.CurrentLocale == Locale.ZhHant) {
    if (KgLocale040.Rows.TryGetValue(english.Format, out var row)) return string.Format(CultureInfo.InvariantCulture,
     Localization.CurrentLocale == Locale.Ja ? row.Japanese : row.Traditional,
     Localization.CurrentLocale == Locale.Ja ? english.GetArguments() : chinese.GetArguments());
    MissingTranslations.Add(english.Format); return Localization.CurrentLocale == Locale.Ja ? english.ToString(CultureInfo.InvariantCulture) : chinese.ToString(CultureInfo.InvariantCulture);
   }
   if (LoadRuntime(Localization.CurrentLocale).TryGetValue(english.Format, out var localized) && !string.IsNullOrEmpty(localized))
    return string.Format(CultureInfo.InvariantCulture, localized, english.GetArguments());
   MissingTranslations.Add(english.Format); return english.ToString(CultureInfo.InvariantCulture);
  }
 }
}
