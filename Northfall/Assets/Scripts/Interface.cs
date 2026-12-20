using UnityEngine;
using static Northfall.Surface;

namespace Northfall
{
    public sealed partial class Entry
    {
        readonly string[] numbers=new string[1000];
        string Number(int n)=>n>=0 && n<numbers.Length?(numbers[n]??=n.ToString()):n.ToString();
        void Label(string s,float x,float y,int size=18)=>ui.Text(s,x,y,size,White);
        void Header(string title,string sub)
        {
            ui.Shade();float x=W/2-526;
            ui.Fill(new Rect(x,54,6,56),Orange);
            Label(title,x+24,69,32);ui.Text(sub,x+25,103,15,Muted);
            ui.Button(Back,new Rect(W/2+388,54,138,52),"Назад","undo-2");
        }
        readonly float[] frameTimes=new float[240];
        int frameCount;
        float windowTime;
        string frameStats="FPS";
        void TrackFrame()
        {
            float ms=Time.unscaledDeltaTime*1000;
            frameTimes[frameCount++]=ms;
            windowTime+=ms;
            if(windowTime>=1000 || frameCount==frameTimes.Length)
            {
                System.Array.Sort(frameTimes,0,frameCount);
                frameStats=$"{frameCount*1000/windowTime:0} FPS    P95  {frameTimes[Mathf.CeilToInt(frameCount*.95f)-1]:0.0} ms";
                frameCount=0;windowTime=0;
            }
            ui.Fill(new Rect(W-316,89,292,40),Ink);
            ui.Text(frameStats,W-170,109,16,White,true);
        }
        void PaintUI()
        {
            ui.Begin();float cx=W/2,cy=H/2;
            switch(mode)
            {
                case ScreenMode.Title:
                    ui.Fill(new Rect(-200,-200,W*.78f+200,H+400),new Color(.01f,.025f,.032f,.97f),"fade");
                    float x=W*.076f;
                    ui.Icon("mountain-snow",x+27,cy-224,55,Orange);
                    ui.Text("СЕВЕРНЫЙ  АРХИПЕЛАГ     /     07",x+72,cy-222,15,White);
                    Label("NORTHFALL",x-5,cy-148,72);
                    ui.Fill(new Rect(x,cy-92,53,4),Orange);
                    Label("Остров Маячный",x,cy-47,23);
                    ui.Text("Одиночное выживание",x,cy-16,16,Muted);
                    ui.Button(saved!=null?Continue:StartNew,new Rect(x,cy+35,330,66),saved!=null?"Продолжить":"Высадиться","play",true);
                    if(saved!=null)ui.Button(StartNew,new Rect(x,cy+111,330,54),"Новая игра","tent-tree");
                    ui.Button(Tune,new Rect(x,cy+175,330,54),"Настройки","settings-2");
                    ui.Button(Info,new Rect(x,H-72,210,43),"Авторы и права");
                    ui.Text("59° 18′ N     146° 07′ E",W-250,H-48,16,White);
                    break;
                case ScreenMode.Loading:
                    ui.Fill(new Rect(-400,-300,W+800,H+600),Ink);
                    ui.Icon("mountain-snow",cx,cy-70,72,Orange);
                    ui.Text("NORTHFALL",cx,cy+10,44,White,true);
                    ui.Text("Подготовка побережья",cx,cy+72,19,Muted,true);
                    break;
                case ScreenMode.NewRun:
                case ScreenMode.Pause:
                case ScreenMode.Death:
                    ui.Shade();
                    bool lost=mode==ScreenMode.Death,reset=mode==ScreenMode.NewRun;
                    ui.Icon(lost?"skull":reset?"triangle-alert":"pause",cx,cy-200,55,Orange);
                    ui.Text(lost?"Вы погибли":reset?"Начать заново?":"Пауза",cx,cy-122,38,White,true);
                    if(lost || reset)
                    {
                        ui.Text(reset?"Новое прохождение заменит текущее сохранение.":"Вещи остались на месте гибели. Вернитесь за рюкзаком.",cx,cy-49,18,Muted,true);
                        ui.Button(lost?Revive:ApplyNew,new Rect(cx-170,cy+14,340,65),lost?"Вернуться на берег":"Начать новую игру",null,true);
                        if(reset)ui.Button(Back,new Rect(cx-170,cy+92,340,52),"Отмена");
                    }
                    else
                    {
                        ui.Button(Back,new Rect(cx-165,cy-51,330,57),"Продолжить","play",true);
                        ui.Button(Save,new Rect(cx-165,cy+17,330,57),"Сохранить","save");
                        ui.Button(Tune,new Rect(cx-165,cy+85,330,57),"Настройки","settings-2");
                        ui.Button(ToMenu,new Rect(cx-165,cy+153,330,57),"Сохранить и выйти","log-out");
                    }
                    break;
                case ScreenMode.Layout:
                    Controls(true);
                    ui.Fill(new Rect(cx-247,cy-86,494,164),Ink);
                    ui.Text("Перетащите кнопки на новые места",cx,cy-43,20,White,true);
                    ui.Button(Restore,new Rect(cx-214,cy,199,50),"Сбросить");
                    ui.Button(Back,new Rect(cx+15,cy,199,50),"Готово","check",true);
                    break;
                case ScreenMode.Options:
                    Header("Настройки","Графика, звук и сенсорное управление");
                    float l=cx-450;
                    for(int i=0;i<4;i++)ui.Button(Tier+i,new Rect(l+226*i,157,216,57),QualityNames[i],null,i==options.quality);
                    Adjust("Масштаб рендера",Scales[options.scale]+" %",MinusScale,PlusScale,258);
                    Adjust("Чувствительность",options.sensitivity.ToString("0.0"),MinusSens,PlusSens,328);
                    Adjust("Громкость",Mathf.RoundToInt(options.volume*100)+" %",MinusVolume,PlusVolume,398);
                    ui.Button(Fast,new Rect(l,457,436,58),options.fast?"Цель   120 FPS":"Цель   60 FPS","move-up-right",options.fast);
                    ui.Button(Edit,new Rect(cx+5,457,436,58),"Расположение кнопок","move");
                    ui.Text("Частота кадров зависит от нагрузки и режима экрана.",l,557,16,Muted);
                    ui.Text("В редакторе   WASD  /  мышь  /  E  /  R  /  Tab  /  B  /  Esc",l,604,16,Muted);
                    ui.Button(Monitor,new Rect(cx+145,573,298,58),"Счётчик FPS и P95","audio-lines",options.monitor);
                    break;
                case ScreenMode.Inventory:InventoryUI();break;
                case ScreenMode.Workshop:
                    Header("Строительство","Установите фундамент на земле. Для остальных частей наведитесь на фундамент.");
                    for(int i=0;i<4;i++)
                    {
                        float px=cx-516+i*261;
                        ui.Fill(new Rect(px,193,248,303),Panel);ui.Icon(PartIcons[i],px+124,264,75,White);
                        ui.Text(Rules.PartTitles[i],px+124,342,23,White,true);
                        ui.Text(Rules.WoodCost[i]+" ед. дерева",px+124,389,17,Muted,true);
                        ui.Button(Plan+i,new Rect(px+14,429,220,53),"Разместить",null,true);
                    }
                    ui.Text("Наведитесь вблизи на свою постройку, чтобы усилить её или разобрать.",cx,555,18,White,true);
                    ui.Text("Усиление требует 8 камней, следующий уровень — 8 руды.",cx,592,16,Muted,true);
                    break;
                case ScreenMode.Credits:
                    Header("Авторы и лицензии","NORTHFALL   /   Остров Маячный");
                    string[] lines={"Модели и материалы     Poly Haven, CC0","Звуки     rubberduck, CC0. Шаги — swuing и congusbongus, CC BY 3.0.",
                    "Fox     PixelMannen, CC0. Риг и анимация — tomkranis, CC BY 4.0.",
                    "Перевод Fox в glTF     @AsoboStudio и @scurest, CC BY 4.0.",
                    "Анимации адаптированы для Unity и сохранены в виде ключевых поз.",
                    "Иконки     Lucide Contributors и Cole Bemis, ISC и MIT.",
                    "Шрифт     Noto Sans, SIL OFL 1.1.",
                    "creativecommons.org/licenses/by/4.0/     •     creativecommons.org/licenses/by/3.0/"};
                    for(int i=0;i<lines.Length;i++)ui.Text(lines[i],cx-494,181+i*55,18,i==7?Muted:White);
                    break;
                case ScreenMode.Playing: HUD(); Controls(false);break;
            }
            if(Time.unscaledTime<tipUntil)
            {
                ui.Fill(new Rect(cx-268,H-164,536,42),Ink);
                ui.Text(tip,cx,H-143,17,White,true);
            }
            ui.End();
        }
        void Adjust(string title,string val,int less,int more,float y)
        {
            float x=W/2-450;ui.Fill(new Rect(x,y-30,894,60),Panel);
            Label(title,x+23,y,19);ui.Button(less,new Rect(x+616,y-26,65,52),"−");
            ui.Text(val,x+754,y,19,White,true);ui.Button(more,new Rect(x+823,y-26,65,52),"+");
        }
        void InventoryUI()
        {
            Header("Рюкзак","Перетащите предмет. Верхний ряд соответствует панели быстрого доступа.");
            float l=W/2-526,top=157,right=W/2+39;
            for(int i=0;i<24;i++)SlotUI(i,new Rect(l+i%6*89,top+i/6*89,82,82),i==inspected,Slot+i);
            if(inspected>=0 && state.bag[inspected].count>0)
            {
                var a=state.bag[inspected];Label(a.Title+"   × "+a.count,l,top+394,22);
                if(a.item==Item.Water || a.item==Item.Meal || a.item==Item.Dressing)ui.Button(Eat,new Rect(l,top+431,230,54),"Использовать",null,true);
                ui.Button(Drop,new Rect(l+244,top+431,217,54),"Выложить","boxes");
            }
            ui.Text("РЕЦЕПТЫ",right,top-23,15,Muted);
            for(int i=0;i<Rules.Book.Length;i++)
            {
                var recipe=Rules.Book[i];var o=recipe.output;float y=top+83*i;
                ui.Fill(new Rect(right,y,489,76),Panel);
                ui.Icon(ItemIcons[(int)o.item],right+33,y+36,36,White);
                Label(o.Title+(o.count>1?"  × "+o.count:""),right+65,y+21);
                float next=right+66;
                foreach(var a in recipe.cost)
                {
                    ui.Icon(ItemIcons[(int)a.item],next+10,y+52,18,Muted);
                    ui.Text(Number(rules.Count(a.item))+"/"+Number(a.count),next+26,y+52,14,rules.Count(a.item)>=a.count?Lime:Orange);
                    next+=96;
                }
                ui.Button(Craft+i,new Rect(right+365,y+10,114,55),"Создать",null,rules.Craft(i,false));
            }
            if(drag>=0 && state.bag[drag].count>0)ui.Icon(ItemIcons[(int)state.bag[drag].item],dragPoint.x,dragPoint.y,52,Orange);
        }
        void SlotUI(int i,Rect r,bool on,int action)
        {
            var a=state.bag[i];
            ui.Fill(r,on?new Color(.63f,.28f,.12f,.93f):new Color(.044f,.079f,.083f,.8f));
            ui.Fill(new Rect(r.x,r.yMax-4,r.width,4),on?Orange:i<6?Muted:Divider);
            if(a.count>0)
            {
                ui.Icon(ItemIcons[(int)a.item],r.center.x,r.center.y-3,36,White);
                if(a.count>1)ui.Text(Number(a.count),r.xMax-21,r.yMax-16,14,White,true);
            }
            if(i<6)ui.Text(Number(i+1),r.x+7,r.y+13,11,Muted);
            ui.ZoneAt(r,action);
        }
        void Controls(bool layout)
        {
            for(int id=Move;id<=Pause;id++)
            {
                var p=Center(id);float d=Sizes[id];
                bool held=id==Run&&run || id==Duck&&crouch || id==Aim&&aim || id==Fire&&fire;
                ui.Icon("disc",p.x,p.y,d,held?Orange:new Color(.018f,.036f,.039f,.47f));
                ui.Icon("ring",p.x,p.y,d,new Color(1,1,1,.42f));
                if(id==Move)ui.Icon("disc",p.x+stick.x*51,p.y-stick.y*51,67,new Color(1,1,1,.55f));
                else ui.Icon(ControlIcons[id],p.x,p.y,d*.46f,White);
                ui.ZoneAt(new Rect(p.x-d/2,p.y-d/2,d,d),id);
            }
        }
        void Meter(float y,string icon,float val,Color color)
        {
            ui.Fill(new Rect(27,y,190,33),Ink);ui.Icon(icon,46,y+16,20,color);
            ui.Fill(new Rect(65,y+12,104,9),Divider);ui.Fill(new Rect(65,y+12,104*Mathf.Clamp01(val/100),9),color);
            ui.Text(Number(Mathf.CeilToInt(Mathf.Max(0,val))),191,y+16,15,White,true);
        }
        void HUD()
        {
            float x=W/2,y=H/2;
            if(options.monitor)TrackFrame();
            Meter(26,"heart-pulse",state.health,new Color(1,.4f,.32f));
            Meter(63,"drumstick",state.hunger,Lime);Meter(100,"droplet",state.thirst,Blue);
            ui.Fill(new Rect(x-178,20,356,42),new Color(.02f,.04f,.04f,.55f));
            for(int i=-3;i<=3;i++)
            {
                int k=Mathf.RoundToInt(state.yaw/15)+i;float offset=Mathf.DeltaAngle(state.yaw,k*15)*3.25f;
                if(Mathf.Abs(offset)>161)continue;
                int a=(k%24+24)%24;
                ui.Text(a==0?"С":a==6?"В":a==12?"Ю":a==18?"З":Number(a*15),x+offset,40,15,a%6==0?Orange:White,true);
            }
            ui.Fill(new Rect(x-2,56,4,10),Orange);
            ui.Icon(state.hour>=6 && state.hour<18?"sun":"moon",W-200,46,22,White);
            Label(clock,W-180,46,16);
            ui.Icon("disc",x,y,6,White);
            if(hitUntil>Time.unscaledTime)ui.Icon("x",x,y,30,Orange);
            if(hurtUntil>Time.unscaledTime)ui.Fill(new Rect(-200,-200,W+400,H+400),new Color(.88f,.1f,.04f,.14f));
            for(int i=0;i<6;i++)SlotUI(i,new Rect(x-235+i*79,H-99,73,73),i==state.selected,Hot+i);
            if(state.Held==Item.Pistol)
                ui.Text(reload>0?"Перезарядка":Number(state.magazine)+"  /  "+Number(rules.Count(Item.Rounds)),x,H-115,18,White,true);
            if(plan>=0)
            {
                ui.Button(Rotate,new Rect(x-181,93,174,48),"Поворот","rotate-cw");
                ui.Button(CancelBuild,new Rect(x+7,93,174,48),"Отмена","x");
                ui.Text(canBuild?"Удар для установки":"Нужно свободное место и ресурсы",x,y+52,17,canBuild?Lime:White,true);
            }
            else if(target!=null)
            {
                ui.Fill(new Rect(x-196,y+35,392,42),Ink);
                ui.Text(target.Title+(target.kind==Kind.Drop || target.kind==Kind.Case?"    /    Забрать":""),x,y+55,17,White,true);
                if(target.piece!=null)
                {
                    ui.Button(Upgrade,new Rect(x-191,y+82,185,51),target.piece.tier==2?"Максимум":"Усилить","shield-plus",true,target.piece.tier==2);
                    ui.Button(Dismantle,new Rect(x+6,y+82,185,51),"Разобрать","hammer");
                }
            }
        }
    }
}
