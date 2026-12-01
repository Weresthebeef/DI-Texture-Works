namespace DITextureWorks;

public static class AssetTreePages
{
 public const int PageSize=600;
 public sealed record Asset(CharacterEntry Entry,List<TextureEntry> Textures);
 public sealed record Page(string Name,List<Asset> Assets);
 public static IEnumerable<Page> Build(TextureIndex index,string filter)
 {
  foreach(var category in index.Characters.GroupBy(AssetScopes.Category).OrderBy(g=>g.Key,StringComparer.OrdinalIgnoreCase))
  {
   var matches=new List<Asset>();
   foreach(var entry in category.OrderBy(c=>c.Name,StringComparer.OrdinalIgnoreCase).ThenBy(c=>c.AssetPath,StringComparer.Ordinal))
   {
    bool nameMatch=entry.Name.Contains(filter,StringComparison.OrdinalIgnoreCase)||category.Key.Contains(filter,StringComparison.OrdinalIgnoreCase)||entry.AssetPath.Contains(filter,StringComparison.OrdinalIgnoreCase);
    var textures=nameMatch?entry.Textures:entry.Textures.Where(t=>t.Id.Contains(filter,StringComparison.OrdinalIgnoreCase)||t.Material.Contains(filter,StringComparison.OrdinalIgnoreCase)).ToList();
    if(nameMatch||textures.Count>0)matches.Add(new(entry,textures));
   }
   int page=0;
   foreach(var chunk in matches.Chunk(PageSize))
   {
    page++;yield return new(category.Key+(page==1?"":" "+Roman(page)),chunk.ToList());
   }
  }
 }
 public static string Roman(int number)
 {
  if(number<1)throw new ArgumentOutOfRangeException(nameof(number));
  var text=new System.Text.StringBuilder();
  foreach(var (value,symbol) in new[]{(1000,"M"),(900,"CM"),(500,"D"),(400,"CD"),(100,"C"),(90,"XC"),(50,"L"),(40,"XL"),(10,"X"),(9,"IX"),(5,"V"),(4,"IV"),(1,"I")})
   while(number>=value){text.Append(symbol);number-=value;}
  return text.ToString();
 }
}
