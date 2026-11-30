using System.Text.RegularExpressions;
namespace Elvorysa.Mobile.Configuration;

// OS verification establishes app/domain association. Route validation independently
// rejects sensitive paths, query/fragment, credentials, ports and normalization tricks.
public static class DeepLinks
{
    public static string? Route(string? raw)
    {
        if(raw is null||raw.Length>260||!Uri.TryCreate(raw,UriKind.Absolute,out var uri)||
            !uri.IsDefaultPort||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))return null;
        string? kind=null;string? prefix=null;
        if(uri.Scheme.Equals("elvorysa",StringComparison.OrdinalIgnoreCase)&&uri.Host is "product" or "collections")
        {kind=uri.Host;prefix="elvorysa://"+kind+"/";}
        else if(uri.Scheme.Equals("https",StringComparison.OrdinalIgnoreCase)&&uri.Host=="elvorysa.com")
        {
            foreach(var name in new[]{"product","collections"})
            {
                var candidate="https://elvorysa.com/"+name+"/";
                if(raw.StartsWith(candidate,StringComparison.OrdinalIgnoreCase)){kind=name;prefix=candidate;break;}
            }
        }
        if(kind is null||prefix is null||!raw.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return null;
        var slug=raw[prefix.Length..];
        if(slug.Length>(kind=="product"?220:180)||!Regex.IsMatch(slug,"^[a-z0-9]+(?:-[a-z0-9]+)*$",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50)))return null;
        return "/"+kind+"/"+slug;
    }
}
