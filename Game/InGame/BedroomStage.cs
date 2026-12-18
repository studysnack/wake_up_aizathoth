using Godot;
using WakeUpAizathoth.Game.Characters;
using WakeUpAizathoth.Game.Story;

namespace WakeUpAizathoth.Game.InGame;

public partial class BedroomStage : Control
{
    public CharacterRig Rig { get; private set; }
    public int Stopped { get; set; }
    public bool PuzzleActive { get; set; }
    public bool Aligned { get; set; }
    private float _t;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Rig = GD.Load<PackedScene>("res://Scenes/Characters/AzathothRig.tscn").Instantiate<CharacterRig>();
        AddChild(Rig);
        Rig.Position = new(1405,561);
        Rig.Scale = new(1.12f,1.12f);
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var center = new Vector2(1380,488);
        DrawRect(new(0,0,1920,1200),new("100f26"));
        for (int i=14;i>=1;i--) DrawCircle(center,58*i,new Color(.28f,.19f,.48f,.059f));
        for (int i=0;i<320;i++)
        {
            Vector2 p = new(i*719%1920,(i*i*13+i*431)%1200);
            var star = new Color("f2d8a7",.55f+.33f*Mathf.Sin(_t+i));
            DrawCircle(p, i%3+1,star);
            if (i%12==0)
            {
                DrawLine(p-new Vector2(0,11),p+new Vector2(0,11),star,2);
                DrawLine(p-new Vector2(6,0),p+new Vector2(6,0),star,2);
            }
        }
        DrawLibrary();
        if (Stopped >= 2 && !Aligned)
        {
            // 단말기 소유자 칸이 지워지고 다음 고장부터 뒷모습이 화면에 남는다.
            DrawRect(new(158,744,290,165),new("17172f"));
            DrawRect(new(158,744,290,165),new("887ba5"),false,2);
            DrawLine(new(182,796),new(410,796),new("887ba5"),2);
            DrawString(ThemeDB.FallbackFont,new(184,783),"ID    —",HorizontalAlignment.Left,-1,24,new("b6aacd"));
            if (Stopped >= 3)
            {
                DrawCircle(new(304,840),24,new("76688f"));
                DrawArc(new(304,900),39,Mathf.Pi,Mathf.Tau,30,new("76688f"),21,true);
            }
        }
        DrawSetTransform(center,-.14f,new(1,.43f));
        for (int i=0;i<3;i++) DrawArc(Vector2.Zero,600+92*i,0,Mathf.Tau,170,new("685478"),3,true);
        Color[] colors = [new("f5cc78"),new("f394ae"),new("8cb9f9"),new("90e4be")];
        Vector2[] slots = [new(182,350),new(387,539),new(620,339),new(818,553)];
        for(int i=0;i<4;i++)
        {
            Vector2 p = Aligned ? new(163+i*225,502) : slots[i];
            if(i>=Stopped) p.Y += Mathf.Sin(_t*1.5f+i)*15;
            DrawSetTransform(p,0,Vector2.One);
            Color c = i<Stopped ? new("6c6481") : colors[i];
            DrawCircle(Vector2.Zero,94,new("17172f"));
            DrawArc(Vector2.Zero,94,0,Mathf.Tau,100,c,2,true);
            if (i==0)
            {
                DrawCircle(new(0,42),12,c);
                DrawColoredPolygon([new(-51,36),new(-36,14),new(-29,-32),new(0,-53),new(29,-32),new(36,14),new(51,36)],c);
                DrawCircle(new(0,-50),9,c);
            }
            if (i==1)
            {
                DrawRect(new(-51,0,102,44),c);
                DrawLine(new(-51,-6),new(36,-50),c,12,true);
                DrawCircle(new(0,18),6,new("17172f"));
            }
            if (i==2)
                for(int k=-2;k<=2;k++)
                {
                    float h=109-22*Mathf.Abs(k);
                    DrawRect(new(k*21-8,51-h,16,h),c);
                }
            if (i==3)
            {
                for(int k=0;k<7;k++) DrawRect(new(-60+17*k,-38,15,76),c);
                foreach(int k in new[]{1,2,4,5,6}) DrawRect(new(-66+17*k,-38,10,43),new("17172f"));
            }
        }
        DrawSetTransform(Vector2.Zero);
        if (PuzzleActive) DrawRect(new(0,0,1920,1200),new("08061a68"));
    }

    private void DrawLibrary()
    {
        Color[] bindings = [new("433650"),new("725269"),new("3e4561"),new("4c545c"),new("433654")];
        DrawRect(new(0,0,963,882),new("211d32"));
        for (int bay=0;bay<3;bay++)
        {
            float left=16+bay*314;
            for (int row=0;row<4;row++)
            {
                float bottom=211+row*216;
                for (int i=0;i<10;i++)
                {
                    int seed = (bay*53+row*37+i*17)%97;
                    float height=94+seed*.9f;
                    float x=left+30*i;
                    DrawRect(new(x,bottom-height,27,height),bindings[seed%bindings.Length]);
                    DrawRect(new(x+3,bottom-height+10,21,3),new("a48673"));
                    DrawRect(new(x+3,bottom-15,21,2),new("b68a79"));
                    if (seed%3==1) DrawRect(new(x+9,bottom-height+23,8,27),new("be997d"));
                }
                DrawRect(new(left,bottom,300,12),new("65464e"));
                DrawRect(new(left,bottom,300,2),new("b28471"));
            }
            DrawRect(new(left-14,0,14,880),new("372939"));
        }
        DrawRect(new(0,0,960,880),new("0e0d2482"));
        DrawRect(new(960,0,22,880),new("584053"));
        DrawRect(new(967,0,3,880),new("c49572"));
        DrawRect(new(0,875,1920,325),new("593e46"));
        DrawRect(new(0,875,1920,8),new("c49473"));
        for (int i=0;i<9;i++)
            DrawLine(new(i*230,880),new((i-4)*300+920,1200),new("412f3b"),4);
        DrawRect(new(0,1152,1920,48),new("372837"));
        DrawRect(new(0,1152,1920,3),new("976c5d"));
    }
}
