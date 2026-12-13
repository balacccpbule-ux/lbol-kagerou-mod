using LBoL.Core;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace KagerouPrototype {
 public static class KgLocale {
  // Read the live locale so switching languages never leaves cached Chinese labels.
  public static bool English => Localization.CurrentLocale == Locale.En;
  public static bool WesternPunctuation=>English||Localization.CurrentLocale==Locale.Ko;
  public static readonly HashSet<string> MissingTranslations=new HashSet<string>();
  public static string Text(string chinese, string english) {
   switch(Localization.CurrentLocale){
    case Locale.En:return english;
    case Locale.Ko:
     if(KgLocaleKo.Rows.TryGetValue(english,out var korean))return korean;
     MissingTranslations.Add(english);return english;
    case Locale.Ja:case Locale.ZhHant:
     if(KgLocale040.Rows.TryGetValue(english,out var row))return Localization.CurrentLocale==Locale.Ja?row.Japanese:row.Traditional;
     MissingTranslations.Add(english);return Localization.CurrentLocale==Locale.Ja?english:chinese;
    default:return chinese;
   }
  }
  // Keep argument positions until after translation; interpolated text must not
  // become a lookup key containing live levels or damage numbers.
  public static string Format(FormattableString chinese,FormattableString english){
   if(Localization.CurrentLocale==Locale.En)return english.ToString(CultureInfo.InvariantCulture);
   if(Localization.CurrentLocale==Locale.Ko){
    if(KgLocaleKo.Rows.TryGetValue(english.Format,out var korean))return string.Format(CultureInfo.InvariantCulture,korean,english.GetArguments());
    MissingTranslations.Add(english.Format);return english.ToString(CultureInfo.InvariantCulture);
   }
   if(Localization.CurrentLocale==Locale.Ja||Localization.CurrentLocale==Locale.ZhHant){
    if(KgLocale040.Rows.TryGetValue(english.Format,out var row))return string.Format(CultureInfo.InvariantCulture,
     Localization.CurrentLocale==Locale.Ja?row.Japanese:row.Traditional,
     Localization.CurrentLocale==Locale.Ja?english.GetArguments():chinese.GetArguments());
    MissingTranslations.Add(english.Format);
   }
   return chinese.ToString(CultureInfo.InvariantCulture);
  }
 }
}
