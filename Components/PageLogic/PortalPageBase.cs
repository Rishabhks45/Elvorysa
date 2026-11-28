using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;
using GlowBeauty.Models;

namespace GlowBeauty.Components.PageLogic;

public abstract class PortalPageBase : ComponentBase
{
    [Inject] protected NavigationManager Nav { get; set; } = default!;
    [Inject] protected PortalState State { get; set; } = default!;

 protected string? Section=>Nav.ToBaseRelativePath(Nav.Uri).Split('?')[0].TrimEnd('/').Split('/').ElementAtOrDefault(1);
 protected bool IsAdmin=>Nav.ToBaseRelativePath(Nav.Uri).StartsWith("admin",StringComparison.Ordinal);protected string Role=>IsAdmin?"Admin":"Vendor";protected string Base=>IsAdmin?"/admin":"/vendor";protected PortalSection[] Sections=>IsAdmin?PortalData.Admin:PortalData.Vendor;protected PortalSection? Current=>Sections.FirstOrDefault(s=>s.Key==Section);protected string Title=>Section==null?"Dashboard":Current?.Label??"Page not found";
 protected string Search="",Status="",Message="",Period="Last 6 months";protected bool MenuOpen;protected string[]? EditValues,Editing;
 protected List<string[]> Records=>Current==null?new():State.Get(Base+"/"+Section,Current);protected IEnumerable<string[]> Visible=>Records.Where(r=>(Status==""||r.Last()==Status)&&(Search==""||r.Any(c=>c.Contains(Search,StringComparison.OrdinalIgnoreCase))));
 protected (string Name,string Value,string Change)[] Metrics=>IsAdmin?[("Marketplace revenue","₹8,42,500","↑ 12.4%"),("Total orders","1,284","↑ 8.2%"),("Active vendors","38","↑ 4 this month"),("Customers","6,482","↑ 16.1%")] :[("Total sales","₹78,700","↑ 12.4%"),("Orders","184","↑ 8.2%"),("Active products","24","3 low stock"),("Net payout","₹70,830","Demo settlement")];
 protected readonly (string Month,int Value)[] Bars=[("Jun",38),("Jul",54),("Aug",47),("Sep",69),("Oct",62),("Nov",82)];
 protected override void OnParametersSet(){Search="";Status="";Message="";Close();MenuOpen=false;}
 protected void New(){if(Current==null)return;Editing=null;EditValues=Enumerable.Repeat("",Current.Columns.Length).ToArray();}
 protected void Edit(string[] r){Editing=r;EditValues=r.ToArray();}
 protected void Save(){if(EditValues==null)return;if(Editing==null)Records.Add(EditValues.ToArray());else Array.Copy(EditValues,Editing,EditValues.Length);Message="Demo record saved.";Close();}
 protected void Delete(){if(Editing!=null)Records.Remove(Editing);Message="Demo record removed.";Close();}
 protected void Close(){Editing=null;EditValues=null;}

}
