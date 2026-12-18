using Godot;

namespace WakeUpAizathoth.Game.Story;

/// <summary>사진, 정비 공장, 파형 단말기와 소등 장면에 쓰는 임시 삽화.</summary>
public partial class FilmBackdrop : Control
{
    public string FrameId { get; set; } = "C01.001";
    private float _time;
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
    public override void _Process(double delta)
    {
        if (GetParent() is OpeningCutscene cut && cut.Player.Frozen) return;
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var gold = new Color("f5cf91");
        bool extinction = FrameId is "E01.011" or "E01.012";
        DrawRect(new(0,0,1920,1200),new("0a0d1f"));
        if (FrameId is "E01.012" or "C02.010")
        {
            DrawRect(new(0,0,1920,1200),Colors.Black);
            return;
        }
        for(int i=0;i<156;i++)
            DrawCircle(new((i*773)%1920,(i*367)%920),1+i%3,new Color(gold,extinction ? .07f : .42f));
        var center = new Vector2(960,470);
        bool photo = FrameId is "C01.001" or "C01.002" or "C01.003" or "C01.004" or "E01.007" or "E01.008";
        if (photo)
        {
            DrawSetTransform(center,-.058f,Vector2.One);
            DrawRect(new(-540,-319,1080,669),new("ebdcbd"));
            DrawRect(new(-516,-295,1032,572),new("625575"));
            DrawCircle(new(0,-55),206,new("e7b988"));
            for (int i=-2;i<=2;i++)
            {
                float y = -50+Mathf.Abs(i)*38;
                var col = new Color(i==0 ? "282440":"423750");
                DrawCircle(new(190*i,y),74,col);
                DrawRect(new(190*i-86,y+110,172,167-y),col);
                DrawCircle(new(190*i,y+110),86,col);
                DrawLine(new(190*i-32,y+60),new(190*i,y+160),gold,4);
                DrawLine(new(190*i+32,y+60),new(190*i,y+160),gold,4);
                DrawRect(new(190*i-19,y+160,38,48),gold);
            }
            DrawSetTransform(Vector2.Zero);
        }
        else if (FrameId.StartsWith("C02"))
        {
            DrawRect(new(267,185,1386,610),new("142438"));
            DrawRect(new(267,185,1386,610),new("86c5c1"),false,3);
            for(int i=0;i<35;i++)
                DrawLine(new(279+40*i,205),new(279+40*i,777),new("233951"),1);
            for(int r=0;r<4;r++)
            {
                var points=new Vector2[321];
                for(int j=0;j<points.Length;j++)
                {
                    float wave=Mathf.Sin(j*.14f+_time*2)*Mathf.Cos(j*.022f);
                    points[j]=new(320+j*4,310+118*r+wave*(32+r*4));
                }
                DrawPolyline(points,r==0 ? gold : new("9fdfd2"),3,true);
            }
            DrawLine(new(320+(_time*122)%1280,220),new(320+(_time*122)%1280,765),Colors.White,2);
        }
        else
        {
            DrawCircle(new(1200,390),223,extinction ? new("1a1931") : new("c97564"));
            for (int i=0;i<23;i++)
            {
                int h=160+(i*177)%438;
                DrawRect(new(i*88,911-h,85,h),new("1f2138"));
                DrawRect(new(i*88+44,861-h,23,50),new("34334b"));
                if (!extinction)
                    for(int j=0;j<h/38;j++)
                        DrawRect(new(i*88+15,927-h+j*38,51,9),j%3==0 ? gold:new("81596a"));
            }
            DrawRect(new(0,910,1920,290),new("0c0c1d"));
        }
    }
}
