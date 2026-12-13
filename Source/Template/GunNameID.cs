using System.Linq;
using LBoL.ConfigData;
namespace KagerouPrototype {
 // Adapted from new template Source/GunName/GunName.cs: resolve native effect names by config ID.
 public static class GunNameID {
  // Native single-piece claw and sweeping strike; the guns only supply presentation.
  public const string ClawStrike = "剧毒抹消";
  public const string SweepStrike = "RemiHui";
  public static string GetGunFromId(int id)=>GunConfig.AllConfig().FirstOrDefault(x=>x.Id==id)?.Name ?? GunConfig.AllConfig().First(x=>x.Name!="Instant").Name;
 }
}
