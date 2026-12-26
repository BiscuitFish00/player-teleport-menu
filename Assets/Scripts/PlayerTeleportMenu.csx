/*
Player Teleport Menu | s&box Sandbox adaptation
Copyright (c) 2026 OsanasaNyuuin
Original Teleport Menu and icons by Arttu
https://github.com/arttuc/gmod-addons/tree/master/teleportmenu
https://steamcommunity.com/sharedfiles/filedetails/?id=3537609906

MIT License
Copyright (c) 2025 arttuc

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/
using Sandbox;
using Sandbox.UI;
using Sandbox.Platform;
using Sandbox.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;

public sealed class PlayerTeleportMenu : GameObjectSystem, IChatEvent, IMenuBarEvent
{
    // PTM 0.3. The host alone loads and changes policy. Client history stays local.
    public int GoRank { get; set; }
    public int BringRank { get; set; } = 1;
    public int TeleRank { get; set; } = 3;
    int delayTicks=3;
    bool Bypass=true, Notify=true, Commands=true, icons=true;
    string Prefix="/";
    bool preview=Game.IsEditor;
    int limit=5;
    readonly List<string> grants=new();
    readonly List<string> visits=new();
    readonly List<string> pulls=new();
    bool loaded, policyLoaded;
    string account;

    public PlayerTeleportMenu(Scene scene) : base(scene)
    {
        Listen(GameObjectSystem.Stage.StartUpdate, 20, UpdateMenu, "PTM.Menu");
    }

    static string Key(Connection c) => c.SteamId.ToString();
    static int Number(string text,int fallback,int max)
    {
        if(int.TryParse(text,out var n) && n>=0 && n<=max) return n;
        return fallback;
    }
    static void ReadIds(List<string> ids,string text,int max)
    {
        ids.Clear();
        foreach(var id in text.Split(','))
        {
            if(ids.Count>=max) break;
            if(id.Length==17 && ulong.TryParse(id,out var value) && !ids.Contains(id)) ids.Add(id);
        }
    }
    string PathFor(bool policy) => "ptm03-"+account+(policy?"-host.txt":"-client.txt");
    void LoadSettings()
    {
        if(Connection.Local==null) return;
        if(!loaded)
        {
            account=Key(Connection.Local);
            if(account=="0" && !Networking.IsHost) return;
            loaded=true;
            var path=PathFor(false);
            if(FileSystem.Data.FileExists(path))
            {
                var data=FileSystem.Data.ReadAllText(path).Split('|');
                if(data.Length==4)
                {
                    icons=data[0]!="0";
                    limit=Number(data[1],5,128);
                    ReadIds(visits,data[2],limit);
                    ReadIds(pulls,data[3],limit);
                }
            }
        }
        if(!Networking.IsHost || policyLoaded) return;
        policyLoaded=true;
        var file=PathFor(true);
        if(!FileSystem.Data.FileExists(file)) return;
        var parts=FileSystem.Data.ReadAllText(file).Split('|');
        if(parts.Length!=9) return;
        GoRank=Number(parts[0],0,4);
        BringRank=Number(parts[1],1,4);
        TeleRank=Number(parts[2],3,4);
        delayTicks=Number(parts[3],3,240);
        Bypass=parts[4]=="1";
        Notify=parts[5]=="1";
        Commands=parts[6]=="1";
        if(parts[7]=="!" || parts[7]=="." || parts[7]=="/") Prefix=parts[7];
        ReadIds(grants,parts[8],1024);
    }
    static string Bit(bool value) => value?"1":"0";
    void Save(bool policy)
    {
        if(!loaded || (policy && (!Networking.IsHost || !policyLoaded))) return;
        string text=policy
            ? GoRank+"|"+BringRank+"|"+TeleRank+"|"+delayTicks+"|"+Bit(Bypass)+"|"+Bit(Notify)+"|"+Bit(Commands)+"|"+Prefix+"|"+string.Join(",",grants)
            : Bit(icons)+"|"+limit+"|"+string.Join(",",visits)+"|"+string.Join(",",pulls);
        dirty=true;
        FileSystem.Data.WriteAllText(PathFor(policy),text);
    }
    void TrimHistory(List<string> history)
    {
        while(history.Count>limit) history.RemoveAt(history.Count-1);
    }
    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    public void Remember(Guid caller,int op,string key)
    {
        if(Connection.Local?.Id!=caller || limit==0) return;
        var history=op==0?visits:pulls;
        history.Remove(key);
        history.Insert(0,key);
        TrimHistory(history);
        Save(false);
    }

    Menu settings;
    string settingsRoster;
    bool dirty;
    float refreshAt;
    void IMenuBarEvent.PopulateMenuBar(IMenuBarEvent.Event e)
    {
        var menu=e.GetOrAddMenu("PTM",310);
        settings=menu;
        Build(menu);
    }
    void Build(Menu menu)
    {
        LoadSettings();
        settingsRoster=Roster()+Networking.IsHost;
        dirty=false;
        menu.Clear();
        menu.AddOption("#ptm.icons",(Action<bool>)(v=>{ icons=v; Save(false); })).Checked=icons;
        var history=menu.AddMenu("#ptm.limit","history");
        foreach(var count in new int[]{0,1,3,5,10,20,50,128})
            AddLimit(history,count);
        history.AddSeparator();
        history.AddOption("#ptm.clear",(Action)(()=>{ visits.Clear(); pulls.Clear(); Save(false); }));
        if(Game.IsEditor)
            menu.AddOption("#ptm.preview",(Action<bool>)(v=>{ preview=v; })).Checked=preview;
        if(!Networking.IsHost) return;
        menu.AddSeparator();
        var roles=menu.AddMenu("#ptm.roles","lock");
        AddRole(roles,0,"#ptm.goto_title",GoRank);
        AddRole(roles,1,"#ptm.bring_title",BringRank);
        AddRole(roles,2,"#ptm.tele",TeleRank);
        var people=menu.AddMenu("#ptm.grants","group");
        var online=new List<string>();
        foreach(var c in Connection.All)
        {
            if(c.IsHost || Key(c).Length!=17 || online.Contains(Key(c))) continue;
            online.Add(Key(c));
            AddPerson(people,Key(c),c.DisplayName);
        }
        foreach(var id in grants)
            if(!online.Contains(id)) AddPerson(people,id,id);
        if(online.Count==0 && grants.Count==0) people.AddOption("#ptm.empty",(Action)(()=>{})).Enabled=false;
        menu.AddOption("#ptm.chat",(Action<bool>)(v=>{ Commands=v; Save(true); })).Checked=Commands;
        menu.AddOption("#ptm.notify",(Action<bool>)(v=>{ Notify=v; Save(true); })).Checked=Notify;
        var delay=menu.AddMenu("#ptm.delay","timer");
        foreach(var ticks in new int[]{0,1,2,3,4,8,12,20,40,120,240}) AddDelay(delay,ticks);
        menu.AddOption("#ptm.bypass",(Action<bool>)(v=>{ Bypass=v; Save(true); })).Checked=Bypass;
        var prefix=menu.AddMenu("#ptm.prefix","terminal");
        AddPrefix(prefix,"/");
        AddPrefix(prefix,"!");
        AddPrefix(prefix,".");
    }
    void AddLimit(Menu menu,int count)
    {
        menu.AddOption(count.ToString(),(Action)(()=>{
            limit=count; TrimHistory(visits); TrimHistory(pulls); Save(false);
        })).Checked=limit==count;
    }
    void AddDelay(Menu menu,int ticks)
    {
        menu.AddOption((ticks*0.25f).ToString(),(Action)(()=>{ delayTicks=ticks; Save(true); })).Checked=delayTicks==ticks;
    }
    void AddPrefix(Menu menu,string value)
    {
        menu.AddOption(value,(Action)(()=>{ Prefix=value; Save(true); })).Checked=Prefix==value;
    }
    void AddRole(Menu parent,int op,string title,int selected)
    {
        var menu=parent.AddMenu(title,"");
        AddRank(menu,op,0,"#ptm.everyone",selected);
        AddRank(menu,op,1,"#ptm.trusted",selected);
        AddRank(menu,op,2,"#ptm.admins",selected);
        AddRank(menu,op,3,"#ptm.owner",selected);
        AddRank(menu,op,4,"#ptm.disabled",selected);
    }
    void AddRank(Menu menu,int op,int rank,string title,int selected)
    {
        menu.AddOption(title,(Action)(()=>{
            if(!Networking.IsHost) return;
            if(op==0) GoRank=rank;
            else if(op==1) BringRank=rank;
            else TeleRank=rank;
            Save(true);
        })).Checked=rank==selected;
    }
    void AddPerson(Menu people,string id,string name)
    {
        var option=people.AddOption(name,(Action<bool>)(v=>{
            if(!Networking.IsHost) return;
            grants.Remove(id);
            if(v) grants.Add(id);
            Save(true);
        }));
        option.Checked=grants.Contains(id);
        option.Tooltip=id;
    }
    static bool Admin(Connection c) => c!=null && (c.IsHost || Permissions.Has(c,Permissions.Admin));
    bool Allowed(Connection c,int rank)
    {
        if(c==null || rank<0 || rank>=4) return false;
        return rank==0 || c.IsHost || (rank<=2 && Admin(c)) || (rank==1 && grants.Contains(Key(c)));
    }

    static bool Live(Player p) => p.IsValid() && p.Health>0 && p.Controller.IsValid() && p.Controller.Body.IsValid();
    static Connection Match(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        var all=Connection.All.Where(x=>x.DisplayName.Contains(key,StringComparison.OrdinalIgnoreCase)).ToList();
        var exact=all.Where(x=>string.Equals(x.DisplayName,key,StringComparison.OrdinalIgnoreCase)).ToList();
        return exact.Count==1 ? exact[0] : all.Count==1 ? all[0] : null;
    }
    static string TakeName(ref string s)
    {
        s=s.Trim();
        bool quoted=s.StartsWith("\"");
        int end=quoted ? s.IndexOf('"',1) : s.IndexOf(' ');
        if(end<0) return "";
        string value=s.Substring(quoted?1:0,end-(quoted?1:0));
        s=s.Substring(end+1).Trim();
        return value;
    }
    void IChatEvent.OnChatMessage(ChatMessageEvent e)
    {
        if(e.Suppress || e.Sender==null || !Networking.IsHost) return;
        LoadSettings();
        // The addon's .csx cannot register ConCmd. The native say command carries
        // the original names through the same authenticated host event as chat.
        const string legacy="teleportmenu_";
        bool original=e.Message.StartsWith(legacy,StringComparison.OrdinalIgnoreCase);
        if(!original && !Commands) return;
        if(!original && !e.Message.StartsWith(Prefix,StringComparison.Ordinal)) return;
        string line=e.Message.Substring(original?legacy.Length:Prefix.Length).Trim();
        int split=line.IndexOf(' ');
        string verb=(split<0?line:line.Substring(0,split)).ToLowerInvariant();
        int op=verb=="goto"?0:verb=="bring"?1:verb=="teleport"?2:-1;
        if(op<0) return;
        e.Suppress=true;
        if(!Commands) { Tell(e.Sender,"#ptm.commands_off"); return; }
        string rest=split<0?"":line.Substring(split+1).Trim();
        var first=op==2?Match(TakeName(ref rest)):Match(rest.Trim('"'));
        var second=op==2?Match(rest.Trim('"')):null;
        Execute(e.Sender,op,first,second);
    }
    [Rpc.Host]
    public void Request(int op,Guid target)
    {
        if(!Networking.IsHost || Rpc.Caller==null || (op!=0 && op!=1)) return;
        Execute(Rpc.Caller,op,Connection.All.FirstOrDefault(x=>x.Id==target),null);
    }
    readonly Dictionary<Guid,float> last=new();
    readonly Dictionary<Guid,float> attempts=new();
    void Execute(Connection caller,int op,Connection first,Connection second)
    {
        if(!Networking.IsHost || caller==null) return;
        if(!policyLoaded) LoadSettings();
        if(!policyLoaded) return;
        float now=Time.Now;
        if(attempts.Count>128 && attempts.Count>Connection.All.Count+32)
        {
            foreach(var id in attempts.Keys.Where(k=>!Connection.All.Any(c=>c.Id==k)).ToArray())
            { attempts.Remove(id); last.Remove(id); }
        }
        if(attempts.TryGetValue(caller.Id,out var prev) && now-prev<0.15f) return;
        attempts[caller.Id]=now;
        if(!Allowed(caller,op==0?GoRank:op==1?BringRank:TeleRank))
        { Tell(caller,"#ptm.denied"); return; }
        if(!(Bypass && Admin(caller)) && last.TryGetValue(caller.Id,out var when) && now-when<delayTicks*0.25f)
        { Tell(caller,"#ptm.cooldown"); return; }
        var from=op==0?caller:first;
        var to=op==1?caller:op==0?first:second;
        if(from==null || to==null || from==to)
        { Tell(caller,"#ptm.invalid"); return; }
        var mover=Player.FindForConnection(from);
        var anchor=Player.FindForConnection(to);
        if(!Live(mover)||!Live(anchor)||mover.IsSeated||anchor.IsSeated||mover.IsDriving||anchor.IsDriving)
        { Tell(caller,"#ptm.unavailable"); return; }
        if(!Landing(mover,anchor,out var point))
        { Tell(caller,"#ptm.unsafe"); return; }
        last[caller.Id]=now;
        if(op<2)
        {
            using(Rpc.FilterInclude(caller)) Remember(caller.Id,op,Key(first));
        }
        using(Rpc.FilterInclude(from)) MoveOwner(from.Id,point);
        string message=from.DisplayName+" → "+to.DisplayName;
        Tell(caller,message,false);
        if(Notify && from!=caller) Tell(from,message,false);
        if(Notify && to!=caller) Tell(to,message,false);
        new Logger("PTM").Info("[PTM] "+caller.DisplayName+" : "+message);
    }
    void Tell(Connection c,string text,bool translate=true)
    {
        using(Rpc.FilterInclude(c)) Feedback(c.Id,text,translate);
    }
    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    public void Feedback(Guid id,string text,bool translate)
    {
        if(Connection.Local?.Id!=id) return;
        // Resolve on the recipient, using the same game language as UI labels.
        if(translate)
        {
            var token=new Label();
            token.Text=text;
            text=token.Text;
            token.Delete(true);
        }
        Chat.AddText("[PTM] "+text);
    }
    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    public void MoveOwner(Guid id,Vector3 pos)
    {
        if(Connection.Local?.Id!=id) return;
        var p=Player.FindLocalPlayer();
        if(!Live(p)||p.IsSeated) return;
        p.Controller.Body.Velocity=Vector3.Zero;
        p.WorldPosition=pos;
        p.Transform.ClearInterpolation();
    }
    bool Landing(Player mover,Player anchor,out Vector3 point)
    {
        point=default;
        float r=mover.Controller.BodyRadius*MathF.Abs(mover.WorldScale.x)+2;
        float h=mover.Controller.BodyHeight*MathF.Abs(mover.WorldScale.z);
        var box=new BBox(new Vector3(-r,-r,0),new Vector3(r,r,h));
        var origin=anchor.WorldPosition;
        for(int i=0;i<16;i++)
        {
            var dir=Rotation.FromYaw((i%8)*45f)*Vector3.Forward;
            var near=origin+dir*(r+anchor.Controller.BodyRadius*MathF.Abs(anchor.WorldScale.x)+10+(i/8)*36);
            var up=Vector3.Up;
            var path=Scene.Trace.Ray(origin+up*34,near+up*34).IgnoreGameObjectHierarchy(anchor.GameObject)
                .IgnoreGameObjectHierarchy(mover.GameObject).WithoutTags("trigger").Run();
            if(path.Hit || path.StartedSolid) continue;
            var ground=Scene.Trace.Box(box,near+up*24,near-up*56)
                .IgnoreGameObjectHierarchy(mover.GameObject).WithoutTags("trigger").Run();
            if(!ground.Hit || ground.StartedSolid || ground.Normal.z<0.72f) continue;
            var candidate=ground.EndPosition+up*2;
            var check=Scene.Trace.Box(box,candidate,candidate+up).IgnoreGameObjectHierarchy(mover.GameObject).WithoutTags("trigger").Run();
            if(check.StartedSolid || check.Hit) continue;
            point=candidate;
            return true;
        }
        return false;
    }
    Panel host,go,bring,popup;
    Texture orange,blue;
    float next;
    int open=-1;
    string roster;
    static bool Valid(Panel p)=>p!=null && p.IsValid && !p.IsDeleting;
    static Texture Decode(string data)
    {
        using var bitmap=Bitmap.CreateFromBytes(Convert.FromBase64String(data));
        return bitmap.ToTexture();
    }
    void Close()
    {
        if(Valid(popup)) popup.Delete(true);
        popup=null;
        open=-1;
    }
    void ClearMenu()
    {
        Close();
        if(Valid(go)) go.Delete(true);
        if(Valid(bring)) bring.Delete(true);
        go=bring=host=null;
        next=0;
    }
    void UpdateMenu()
    {
        if(!loaded || (Networking.IsHost && !policyLoaded)) LoadSettings();
        if(Valid(settings) && !settings.IsOpen && Time.Now>=refreshAt)
        {
            refreshAt=Time.Now+0.25f;
            if(dirty || settingsRoster!=Roster()+Networking.IsHost) Build(settings);
        }
        var active=SpawnMenuHost.IsOpen && Game.ActiveScene==Scene ? SpawnMenuHost.GetActiveMode() as ContextMenuHost : null;
        if(!icons || !Valid(active) || (Connection.All.Count<2 && !preview))
        {
            if(host!=null) ClearMenu();
            return;
        }
        if(host!=active || !Valid(go) || !Valid(bring))
        {
            ClearMenu();
            host=active;
            orange??=Decode(GoPng);
            blue??=Decode(BringPng);
            go=Shortcut(0,orange,"#ptm.go");
            bring=Shortcut(1,blue,"#ptm.bring");
        }
        if(Time.Now<next) return;
        next=Time.Now+0.25f;
        Arrange();
        if(open>=0 && roster!=Roster()) ShowList(open);
    }
    static Label Caption(Panel parent,string text)
    {
        var label=new Label();
        label.Parent=parent;
        label.Text=text;
        return label;
    }
    static Panel Box(Panel parent,string style)
    {
        var p=new Panel(parent);
        p.Style.Set(style);
        p.AddEventListener("onmousedown",(Action<PanelEvent>)(e=>e.StopPropagation()));
        p.AddEventListener("onmouseup",(Action<PanelEvent>)(e=>e.StopPropagation()));
        return p;
    }
    Panel Shortcut(int op,Texture image,string title)
    {
        var button=Box(host,"position:absolute;width:124px;height:88px;flex-direction:column;align-items:center;pointer-events:all;cursor:pointer;z-index:160;border-radius:8px;");
        var icon=new Image();
        icon.Parent=button;
        icon.Texture=image;
        icon.Style.Set("width:64px;height:64px;pointer-events:none;background-color:rgba(24,43,57,0.39);border-radius:7px;");
        var label=Caption(button,title);
        label.Style.Set("font-size:14px;color:white;font-weight:600;text-shadow:1px 1px 3px black;margin-top:3px;pointer-events:none;");
        button.AddEventListener("onmouseover",(Action)(() => { button.Style.BackgroundColor=Color.White.WithAlpha(0.15f); }));
        button.AddEventListener("onmouseout",(Action)(() => { button.Style.BackgroundColor=Color.Transparent; }));
        button.AddEventListener("onclick",(Action<PanelEvent>)(e=>{e.StopPropagation(); if(open==op) Close(); else ShowList(op);}));
        return button;
    }
    readonly List<Rect> occupied=new();
    void Scan(Panel panel,int depth,Rect bounds,float scale)
    {
        if(depth>12 || !Valid(panel) || panel==go || panel==bring || panel==popup || !panel.IsVisible) return;
        var r=panel.Box.Rect;
        float x=(r.Left-bounds.Left)*scale, y=(r.Top-bounds.Top)*scale;
        float w=r.Width*scale,h=r.Height*scale;
        if(panel.HasClass("tools-menu-slot") && w>0 && h>0) { occupied.Add(new Rect(x,y,w,h)); return; }
        if(x>bounds.Width*scale || y+h<40 || x+w<0 || y>bounds.Height*scale) return;
        if(w>=20 && w<=240 && h>=14 && h<=160 && y>=35)
        {
            occupied.Add(new Rect(x,y,w,h));
            return;
        }
        foreach(var child in panel.Children) Scan(child,depth+1,bounds,scale);
    }
    static bool FindSlots(List<Rect> areas,float width,float height,out Rect a,out Rect b)
    {
        a=b=default;
        int rows=Math.Max(0,(int)((height-42)/100));
        int cols=Math.Max(0,(int)((width-10)/132));
        bool found=false;
        for(int col=0;col<cols;col++)
        for(int row=0;row<rows;row++)
        {
            float x=18+132*col,y=54+100*row;
            if(areas.Any(r=>r.Right>x-3 && r.Left<x+127 && r.Bottom>y-3 && r.Top<y+91)) continue;
            var place=new Rect(x,y,124,88);
            if(!found){ a=place; found=true; }
            else { b=place; return true; }
        }
        return false;
    }
    void Arrange()
    {
        var rect=host.Box.Rect;
        float scale=host.ScaleFromScreen;
        occupied.Clear();
        var root=Scene.Get<SpawnMenuHost>()?.Panel;
        if(Valid(root)) Scan(root,0,rect,scale);
        float width=rect.Width*scale,height=rect.Height*scale;
        if(!FindSlots(occupied,width,height,out var a,out var b))
        {
            go.Style.Display=bring.Style.Display=DisplayMode.None;
            Close();
            return;
        }
        go.Style.Display=bring.Style.Display=DisplayMode.Flex;
        go.Style.Left=a.Left;
        go.Style.Top=a.Top;
        bring.Style.Left=b.Left;
        bring.Style.Top=b.Top;
        if(Valid(popup))
        {
            var slot=open==0?a:b;
            popup.Style.Left=Math.Max(0,slot.Left+408<=width?slot.Left+132:slot.Left-276);
            popup.Style.Top=Math.Max(44,Math.Min(slot.Top,height-400));
        }
    }
    string Roster()=>string.Join("|",Connection.All.Select(c=>c.Id.ToString()+c.DisplayName));
    void ShowList(int op)
    {
        Close();
        open=op;
        roster=Roster();
        popup=Box(host,"position:absolute;width:268px;max-height:380px;flex-direction:column;padding:8px;background-color:rgba(23,31,38,0.98);border-radius:9px;pointer-events:all;z-index:250;box-shadow:0px 6px 20px rgba(0,0,0,0.35);");
        var header=Box(popup,"height:36px;flex-shrink:0;align-items:center;justify-content:space-between;padding:0px 8px;");
        Caption(header,op==0?"#ptm.goto_title":"#ptm.bring_title").Style.Set("font-size:16px;color:white;font-weight:700;");
        var close=Caption(header,"×");
        close.Style.Set("font-size:22px;color:white;cursor:pointer;width:26px;text-align:center;pointer-events:all;");
        close.AddEventListener("onclick",(Action<PanelEvent>)(e=>{e.StopPropagation();Close();}));
        var list=Box(popup,"flex-direction:column;overflow-y:scroll;max-height:326px;pointer-events:all;");
        var history=op==0?visits:pulls;
        var players=Connection.All.Where(c=>c!=Connection.Local).OrderBy(c=>c.DisplayName).ToList();
        var ordered=new List<Connection>();
        foreach(var id in history)
            foreach(var player in players)
                if(Key(player)==id) ordered.Add(player);
        int recent=ordered.Count;
        foreach(var player in players)
            if(!ordered.Contains(player)) ordered.Add(player);
        if(recent>0) Caption(list,"#ptm.recent").Style.Set("font-size:13px;color:#a3cfff;padding:4px;");
        foreach(var person in ordered)
        {
            if(recent>0 && ordered.IndexOf(person)==recent)
                Box(list,"height:1px;flex-shrink:0;background-color:#506070;margin:5px;");
            var row=Box(list,"height:44px;flex-shrink:0;align-items:center;cursor:pointer;pointer-events:all;padding:5px;border-radius:5px;");
            row.Tooltip=Key(person);
            var avatar=new Image();
            avatar.Parent=row;
            avatar.SetTexture("avatar:"+person.SteamId);
            avatar.Style.Set("width:32px;height:32px;border-radius:5px;margin-right:10px;pointer-events:none;");
            Caption(row,person.DisplayName).Style.Set("font-size:15px;color:white;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;pointer-events:none;");
            row.AddEventListener("onmouseover",(Action)(() => { row.Style.BackgroundColor=new Color(0.16f,0.36f,0.58f); }));
            row.AddEventListener("onmouseout",(Action)(() => { row.Style.BackgroundColor=Color.Transparent; }));
            row.AddEventListener("onclick",(Action<PanelEvent>)(e=>{e.StopPropagation();Close();Request(op,person.Id);}));
        }
        if(!list.Children.Any()) Caption(list,"#ptm.empty").Style.Set("padding:10px;color:#bdcbd6;font-size:14px;");
        Arrange();
    }
    // Original 64x64 PNGs, embedded in the script.
    const string GoPng = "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";
    const string BringPng = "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";
}
