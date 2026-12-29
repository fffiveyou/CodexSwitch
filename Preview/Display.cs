using System;
using System.Windows.Forms;
using System.Drawing;

partial class Switcher {
 static readonly Color blue=Color.FromArgb(34,80,168), muted=Color.FromArgb(66,84,105), danger=Color.FromArgb(148,36,36);
 static float DisplayScale(){
  using(var g=Graphics.FromHwnd(IntPtr.Zero))return g.DpiX/96f;
 }
 static void Fit(Form form){
  form.SuspendLayout();
  form.AutoScaleMode=AutoScaleMode.None;
  float z=DisplayScale();
  Func<int,int> px=n=>(int)Math.Round(n*z);
  var size=new Size(px(form.ClientSize.Width),px(form.ClientSize.Height));
  foreach(Control item in form.Controls){
   Rectangle r=item.Bounds;Padding p=item.Padding;
   item.Font=new Font(item.Font.FontFamily,item.Font.SizeInPoints*96f/72f*z,item.Font.Style,GraphicsUnit.Pixel);
   item.Padding=new Padding(px(p.Left),px(p.Top),px(p.Right),px(p.Bottom));
   item.Bounds=Rectangle.FromLTRB(px(r.Left),px(r.Top),px(r.Right),px(r.Bottom));
   var btn=item as Button;
   if(btn!=null){btn.FlatAppearance.BorderSize=0;btn.Cursor=Cursors.Hand;}
  }
  var area=Screen.FromControl(form).WorkingArea;
  form.ClientSize=new Size(Math.Min(size.Width,Math.Max(300,area.Width-56)),Math.Min(size.Height,Math.Max(250,area.Height-84)));
  form.AutoScroll=true;form.AutoScrollMinSize=size;form.ResumeLayout(true);
 }
 static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
 static readonly Color bg=C("10151F"),card=C("1D2635"),fg=C("F2F6FC"),soft=C("B2C0D4"),mint=C("63E4C1"),lilac=C("BDAAFF"),rose=C("FFACAA"),gold=C("FFCE83");
 static void Box(Graphics g,Rectangle r,Color fill,Color edge,float z){
  int d=(int)(22*z);r.Width--;r.Height--;
  using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
   path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
   path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var b=new SolidBrush(fill))g.FillPath(b,path);
   using(var p=new Pen(edge,Math.Max(1,z)))g.DrawPath(p,path);
  }
 }
 static void Put(Graphics g,float z,string s,int x,int y,int w,int h,float size,Color color,bool bold){
  using(var f=new Font("Microsoft YaHei UI",size*z,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
   TextRenderer.DrawText(g,s,f,new Rectangle((int)(x*z),(int)(y*z),(int)(w*z),(int)(h*z)),color,TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
 }
 class Tile:Button{
  bool hover;
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);
   float z=Font.SizeInPoints/10f*g.DpiX/96f;
   if(Font.Unit==GraphicsUnit.Pixel)z=Font.Size/13.33333f;
   bool mode=Text.StartsWith("切换至"),apiMode=Text.Contains("API"),watch=Text.StartsWith("预算");
   bool primary=Text.StartsWith("保存"),bad=Text.Contains("失败")||Text.Contains("挂起")||Text.Contains("恢复");
   Color accent=bad?rose:apiMode?lilac:mint;
   Color face=primary?mint:mode&&!Enabled?(apiMode?C("2D2745"):C("133731")):card;
   if(hover&&Enabled)face=primary?C("92F5D8"):C("2A364A");
   Box(g,ClientRectangle,face,Focused?fg:(!Enabled||hover)?accent:C("39455A"),z);
   if(mode){
    using(var p=new Pen(accent,2*z)){
     p.StartCap=p.EndCap=System.Drawing.Drawing2D.LineCap.Round;
     if(apiMode){
      g.DrawLines(p,new[]{new PointF(26*z,18*z),new PointF(19*z,25*z),new PointF(26*z,32*z)});
      g.DrawLines(p,new[]{new PointF(39*z,18*z),new PointF(46*z,25*z),new PointF(39*z,32*z)});
      g.DrawLine(p,30*z,34*z,35*z,16*z);
     }else{g.DrawEllipse(p,25*z,14*z,12*z,12*z);g.DrawArc(p,19*z,30*z,24*z,15*z,180,180);}
     g.DrawEllipse(p,206*z,17*z,16*z,16*z);
     if(!Enabled)using(var brush=new SolidBrush(accent))g.FillEllipse(brush,210*z,21*z,8*z,8*z);
    }
    Put(g,z,apiMode?"API 按量计费":"ChatGPT 订阅",19,44,214,32,20,fg,true);
    Put(g,z,!Enabled?"正在使用":Tag as string??"切换到此模式  →",20,80,208,24,14,accent,false);
   }else if(watch){
    Put(g,z,"预算保护",20,10,400,25,16,fg,true);
    Put(g,z,Text.Replace("预算保护   ·   ",""),20,37,450,24,14,bad?rose:soft,false);
    Put(g,z,"›",466,11,30,45,29,mint,false);
   }else TextRenderer.DrawText(g,Text,Font,ClientRectangle,primary?bg:bad?rose:fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
  }
 }
 class Summary:Label{
  protected override void OnPaint(PaintEventArgs e){
   float z=Width/504f;var g=e.Graphics;g.Clear(bg);Box(g,ClientRectangle,card,C("39455A"),z);
   string[] a=Text.Split('$');
   Put(g,z,"估算已用  /  USD",20,12,220,24,14,soft,false);
   Put(g,z,"估算剩余  /  USD",268,12,220,24,14,soft,false);
   Put(g,z,a.Length>1?"$"+a[1].Split(' ')[0]:"—",18,37,232,42,25,fg,true);
   Put(g,z,a.Length>2?"$"+a[2]:"未设起始余额",266,37,230,42,25,mint,true);
  }
 }
 void StyleMain(){
  BackColor=bg;ForeColor=fg;DoubleBuffered=true;
  state.TextAlign=ContentAlignment.MiddleRight;state.Text="检查登录状态";
  state.TextChanged+=delegate{state.ForeColor=state.Text.Contains("API")?lilac:mint;};
  info.TextAlign=ContentAlignment.MiddleLeft;
  info.TextChanged+=delegate{
   bool waiting=info.Text.StartsWith("等待");
   info.ForeColor=info.Text.StartsWith("操作失败")?rose:waiting||info.Text.Contains("手动启动")?gold:info.Text.StartsWith("已")?mint:soft;
   foreach(var b in new[]{sub,api}){b.Tag=waiting?"取消等待":null;b.Invalidate();}
  };
  source.ForeColor=soft;input.AccessibleName="OpenAI API Key";input.BorderStyle=BorderStyle.None;input.BackColor=card;input.ForeColor=fg;
  foreach(Control c in Controls)if(c.ForeColor==Color.DimGray)c.ForeColor=soft;
  float z=DisplayScale();
  Paint+=delegate(object sender,PaintEventArgs e){
   e.Graphics.TranslateTransform(AutoScrollPosition.X,AutoScrollPosition.Y);
   var saved=e.Graphics.Save();e.Graphics.ScaleTransform(z,z);e.Graphics.TranslateTransform(28,20);
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var shield=new System.Drawing.Drawing2D.GraphicsPath()){
    shield.AddLines(new[]{new Point(2,5),new Point(16,1),new Point(30,5),new Point(30,13)});
    shield.AddBezier(30,13,30,21,23,28,16,31);shield.AddBezier(16,31,9,28,2,21,2,13);shield.CloseFigure();
    using(var b=new SolidBrush(mint))e.Graphics.FillPath(b,shield);
    using(var p=new Pen(bg,2.4f)){
     for(int i=0;i<2;i++){e.Graphics.DrawLine(p,8,12,23,12);e.Graphics.DrawLines(p,new[]{new Point(19,8),new Point(23,12),new Point(19,16)});e.Graphics.TranslateTransform(32,31);e.Graphics.RotateTransform(180);}
    }
   }e.Graphics.Restore(saved);
   Box(e.Graphics,new Rectangle((int)(28*z),(int)(344*z),(int)(368*z),(int)(42*z)),card,input.Focused?mint:C("61738B"),z);
   using(var p=new Pen(C("303C50")))e.Graphics.DrawLine(p,28*z,300*z,532*z,300*z);
  };
  input.GotFocus+=delegate{Invalidate();};input.LostFocus+=delegate{Invalidate();};
  Fit(this);
 }
 void StyleBudget(){
  panel.BackColor=bg;panel.ForeColor=fg;detail.TextAlign=ContentAlignment.MiddleLeft;
  detail.TextChanged+=delegate{detail.ForeColor=detail.Text.Contains("暂停")||detail.Text.Contains("挂起")||detail.Text.Contains("达到")?rose:mint;};
  panel.Controls.Add(new Label(){Text="暂停条件     任一达到即暂停，填 0 关闭该项，保留一半填 50%",Bounds=new Rectangle(28,181,504,32),ForeColor=mint});
  foreach(Control c in panel.Controls){
   if(c is NumericUpDown){
    c.AccessibleName=panel.Controls[panel.Controls.IndexOf(c)-1].Text;
    c.BackColor=card;c.ForeColor=fg;((NumericUpDown)c).TextAlign=HorizontalAlignment.Left;
    ((NumericUpDown)c).BorderStyle=BorderStyle.None;
   }else if(c is Label&&c!=amount&&c!=detail){
    if(c.Text.StartsWith("本机")){c.ForeColor=gold;c.BackColor=C("30291F");c.Padding=new Padding(14,0,0,0);((Label)c).TextAlign=ContentAlignment.MiddleLeft;}
    else if(c.Text.StartsWith("计费"))c.ForeColor=mint;
    else if(c.ForeColor!=mint)c.ForeColor=soft;
   }
  }
  Fit(panel);
  panel.SuspendLayout();
  for(int i=0;i<nums.Length;i++){
   var field=new NumberField(nums[i],i==3?"%":"$",DisplayScale());
   panel.Controls.Add(field);
  }
  panel.ResumeLayout(true);
 }
 class NumberField:Panel{
  readonly float z;
  readonly string unit;
  
  int Px(float n){return (int)Math.Round(n*z);}
  public NumberField(NumericUpDown n,string suffix,float scale){
   z=scale;unit=suffix;DoubleBuffered=true;BackColor=bg;TabStop=false;TabIndex=n.TabIndex;
   Bounds=new Rectangle(n.Left,n.Top,n.Width,Px(44));
   n.AccessibleName+=unit=="%"?"，百分比":"，美元";
   n.Font=new Font("Segoe UI",Px(n.DecimalPlaces==4?14:16),FontStyle.Bold,GraphicsUnit.Pixel);
   Controls.Add(n);
   n.SetBounds(Px(unit=="%"?14:29),(Height-n.PreferredHeight)/2,Width-Px(unit=="%"?48:39),n.PreferredHeight);
   n.Enter+=delegate{Invalidate();};n.Leave+=delegate{Invalidate();};
   MouseDown+=delegate{n.Focus();};
   foreach(Control child in n.Controls){
    if(child is TextBox)continue;
    child.Paint+=delegate(object sender,PaintEventArgs e){
     var arrow=(Control)sender;
     var g=e.Graphics;g.Clear(card);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     float x=arrow.Width/2f,y=arrow.Height/2f,dx=Math.Min(4*z,x-1);
     using(var pen=new Pen(soft,1.5f*z)){
      for(int k=-1;k<=1;k+=2){
       float mid=y+k*y*.42f;
       g.DrawLines(pen,new[]{new PointF(x-dx,mid),new PointF(x,mid+k*dx*.76f),new PointF(x+dx,mid)});
      }
     }
    };
   }
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);
   Box(g,ClientRectangle,card,ContainsFocus?mint:C("526680"),z);
   if(ContainsFocus){var r=ClientRectangle;r.Inflate(-Px(1),-Px(1));Box(g,r,card,mint,z);}
   Put(g,z,unit,unit=="%"?216:11,0,20,44,15,ContainsFocus?mint:soft,true);
  }
 }
}
