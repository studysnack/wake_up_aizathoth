using Godot;

namespace WakeUpAizathoth.Game.Characters;

public partial class PlaceholderRig : Node2D
{
    public string Pose { get; set; }
    private float _phase;
    [Export] public float Phase { get => _phase; set { _phase = value; QueueRedraw(); } }

    private static readonly Color Ink = new("292139"), Skin = new("f9d8c0"), Gold = new("f4cd87");
    private void Oval(float x, float y, float w, float h, Color color, float angle = 0)
    {
        DrawSetTransform(new Vector2(x, y), angle, new Vector2(w, h) / 110f);
        DrawCircle(Vector2.Zero, 110, color, true, -1, true);
    }

    public override void _Draw()
    {
        float pulse = Mathf.Sin(Phase * Mathf.Pi), cycle = Mathf.Sin(Phase * Mathf.Tau);
        float lift = Pose == "breath_in" ? 23 * pulse : 5 * cycle;
        float turn = Pose == "turn_over" ? 74 * pulse : 0;
        float x = -30 + turn, y = -48 - lift - (Pose == "yawn" ? 22 * pulse : 0);
        bool awake = Pose is "awake_gaze" or "eyes_open";
        DrawArc(new(0,-75), 272, 0, Mathf.Tau, 128, Gold, 2, true);
        DrawArc(new(0,-75), 258, 0, Mathf.Tau, 128, new Color(Gold, .34f), 1, true);
        Oval(0,155,348,108,new("393554"),-.09f);
        Oval(-25,130,320,91,new("d6cbea"),-.09f);
        Oval(x,y+26,239,191,new("4b395f"));
        for (int i=-3;i<=3;i++)
            Oval(x+i*63,y+118-Mathf.Abs(i)*8,79,136,new("6c5789"),i*-.26f);
        Oval(x,y,178,168,new("9076a7"));
        Oval(x,y+16,147,129,Skin);
        for (int i=-2;i<=2;i++)
            Oval(x+i*60,y-76+Mathf.Abs(i)*19,50,97,new("9279ae"),.43f*i+.18f);
        Oval(x-57,y-114,59,10,new("c9b6dd"),-.45f);
        Oval(x+137,y-72,35,35,Gold);
        Oval(x+148,y-83,31,31,new("9279ae"));
        foreach (int sign in new[]{-1,1})
        {
            float eye = x+sign*63;
            Oval(eye+sign*13,y+73,24,8,new("eaa398"));
            float open = awake ? (Pose=="eyes_open" ? Phase : 1) : 0;
            if (open>.03f)
            {
                Oval(eye,y+42,20,30*open,Ink);
                Oval(eye,y+43,11,20*open,Gold);
                Oval(eye-5,y+37,4,5*open,Colors.White);
            }
            else
            {
                DrawSetTransform(Vector2.Zero);
                DrawArc(new(eye,y+15),32,.65f,2.49f,28,Ink,6,true);
            }
        }
        float mouth = Pose switch { "yawn" => 2+21*pulse, "talk_sleepy" => 2+6*Mathf.Abs(Mathf.Sin(Phase*19)), _ => 2 };
        Oval(x,y+87,11,mouth,Ink);
        float sheet = 152-lift-(Pose=="pull_blanket" ? 72*pulse : 0);
        Oval(42,sheet,298,113,new("373063"),-.11f);
        Oval(42,sheet-53,281,54,new("534780"),-.115f);
        for(int i=-3;i<=3;i++)
        {
            Oval(36+i*65,sheet-i*6,4,11,Gold);
            Oval(36+i*65,sheet-i*6,10,3,Gold);
        }
        float reach = Pose switch
        {
            "hand_out_beat" => 107*pulse, "finger_flick" => 123*pulse, "tap_small_bell" => 145*pulse, _ => 0
        };
        Oval(165+reach*.55f,sheet-44-reach*.3f,52+reach*.4f,28,new("b5a0c6"),-.4f);
        float handY=sheet-58-reach*.48f;
        Oval(206+reach,handY,34,22,Skin);
        float beat=Pose=="hand_out_beat" ? 17*Mathf.Sin(Phase*17)*pulse : 0;
        Oval(226+reach,handY-reach*.13f+beat,29,9,Skin,-reach*.008f+beat*.04f);
    }
}
