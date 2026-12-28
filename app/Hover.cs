namespace Whale;
internal sealed partial class Pet {
 Window? hudWindow;
 long hudTicket,manualUntil,hudNext;
 bool showingHud,showManual;
 Rect cardBounds;
 string hudPainted="",balance="查询中…";
 static DateTimeOffset ChinaTime()=>DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
 static bool Peak(DateTimeOffset local){
   var t=local.ToOffset(TimeSpan.FromHours(8));
   return t.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
     && (t.Hour is >=9 and <12 or >=14 and <18);
 }
 void BalanceReply(JsonElement v){
   string s="暂时查不到";
   if(v.TryGetProperty("amount",out var value)&&value.TryGetDecimal(out decimal a)){
     string currency=v.GetProperty("currency").GetString()=="CNY"?"¥":"$";
     s=currency+a.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
     if(v.GetProperty("stale").GetBoolean())s+="（旧值）";
   }
   if(balance!=s){balance=s;hudNext=0;hudPainted="";RefreshHud();}
 }
 Border StatusCard(string amount,DateTimeOffset now){
   var high=Peak(now);
   var rows=new StackPanel();
   void Pair(string label,string value,string tint){
     var row=new DockPanel{Height=28};
     row.Children.Add(Label(label,13,Muted));
     var t=Label(value,15,tint);t.FontWeight=FontWeights.SemiBold;t.TextAlignment=TextAlignment.Right;
     row.Children.Add(t);rows.Children.Add(row);
   }
   Pair("API 余额",amount,White);
   rows.Children.Add(new Border{Height=1,Background=Brush("#394E66"),Margin=new Thickness(0,3,0,3)});
   Pair("当前时段",high?"●  峰价":"●  谷价",high?"#FF747D":"#61ECAA");
   return new Border{Width=220,Padding=new Thickness(15,9,15,9),Background=Brush("#14263C"),CornerRadius=new CornerRadius(14),
      BorderBrush=Brush("#577594"),BorderThickness=new Thickness(1),Child=rows,UseLayoutRounding=true};
 }
 static Rect CardPosition(Rect box,Rect anchor,double width,double height,double gap){
   double top=anchor.Top-gap-height,bottom=anchor.Bottom+gap;
   double x=anchor.X+(anchor.Width-width)*.5,y=top;
   if(y<box.Top){
    if(bottom+height<=box.Bottom)y=bottom;
    else{
      y=anchor.Y+(anchor.Height-height)*.5;
      x=anchor.Left-box.Left>=box.Right-anchor.Right?anchor.Left-gap-width:anchor.Right+gap;
    }
   }
   return new Rect(Math.Clamp(x,box.X,Math.Max(box.X,box.Right-width)),Math.Clamp(y,box.Y,Math.Max(box.Y,box.Bottom-height)),width,height);
 }
 void OpenHud(bool manual,bool test=false){
   if(!IsVisible||drag||pressed||menu!=null||settings!=null)return;
   HideBubble();balance=!opt.Balance?"未启用":offline?"离线预览":!link.Alive?"本地模式":"查询中…";hoverAt=0;showingHud=true;showManual=manual;
   hudTicket++;hudNext=0;nextPoll=0;manualUntil=manual?Now+8000:0;
   hudPainted="";
   if(hudWindow==null){
     var popup=hudWindow=new Window{
       Title="大肥鱼 · 状态",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
       ShowActivated=false,ShowInTaskbar=false,Focusable=false,IsHitTestVisible=false,AllowsTransparency=true,
       Background=null,Topmost=false,Owner=this,WindowStartupLocation=WindowStartupLocation.Manual
     };
     if(test)popup.Opacity=.01;
     var hwnd=new WindowInteropHelper(popup).EnsureHandle();
     DshFocus.SetWindowLongW(hwnd,-20,DshFocus.GetWindowLongW(hwnd,-20)|0x08000000|0x80|0x20);
   }
   RefreshHud();
 }
 void CloseHud(){
   showingHud=showManual=false;hoverAt=0;
   if(hudWindow?.IsVisible==true)hudWindow.Hide();
 }
 void RefreshHud(){
  if(!showingHud||hudWindow==null)return;
  if((showManual&&Now>=manualUntil)||(!showManual&&!body.IsMouseOver)||drag||pressed||menu!=null||settings!=null){
    CloseHud();return;
  }
  if(Now<hudNext)return;
  hudNext=Now+200;
  var pet=DshFocus.Bounds(handle);
  if(pet.IsEmpty){CloseHud();return;}
  var now=ChinaTime();
  var status=balance;
  string paint=status+"|"+now.ToUnixTimeSeconds()/60+"|"+dpi+"|"+work.Size;
  if(hudPainted!=paint){
    var card=StatusCard(status,now);
    card.Measure(new Size(220,double.PositiveInfinity));
    var fit=Math.Min(1,Math.Min((work.Width/dpi-10)/220,(work.Height/dpi-54)/card.DesiredSize.Height));
    hudWindow.Width=Math.Ceiling(220*fit);hudWindow.Height=Math.Ceiling(card.DesiredSize.Height*fit);
    hudWindow.Content=new Viewbox{Stretch=Stretch.Uniform,Child=card};
    hudPainted=paint;
  }
  var safe=work;safe.Inflate(-4*dpi,-4*dpi);safe.Y+=38*dpi;safe.Height-=38*dpi;
  double side=size*dpi;
  var anchor=new Rect(pet.X+pet.Width/2+bodyShift.X*dpi-side/2,pet.Bottom-side,side,side);
  var rect=CardPosition(safe,anchor,hudWindow.Width*dpi,hudWindow.Height*dpi,9*dpi);
  if(!hudWindow.IsVisible||cardBounds!=rect){
    if(!hudWindow.IsVisible){hudWindow.Left=rect.X/dpi;hudWindow.Top=rect.Y/dpi;hudWindow.Show();}
    DshFocus.SetWindowPos(new WindowInteropHelper(hudWindow).Handle,0,(int)Math.Round(rect.X),(int)Math.Round(rect.Y),
       (int)Math.Ceiling(rect.Width),(int)Math.Ceiling(rect.Height),0x14);
    cardBounds=rect;
  }
 }
}
