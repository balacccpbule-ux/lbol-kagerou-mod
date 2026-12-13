namespace KagerouPrototype {
 public static class KgDefinitionId {
  public static string Of(System.Type type){
   var name=type.Name;
   return name.EndsWith("Def",System.StringComparison.Ordinal)?name.Substring(0,name.Length-3):name;
  }
 }
}
