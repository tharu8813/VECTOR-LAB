namespace VectorLab.Game.Menu
{
    // What is said before the game begins, at every start: that crashes are shown as they are, and that this is a game.
    // It stays until somebody has had the time to read it and says so.
    public sealed class StartWarning
    {
        public const float Least=2.5f,Fades=.45f;
        public bool Read { get; private set; }
        public float Since { get; private set; }=-1;
        private float gone;
        public bool Shown=>Since>=0&&!(Read&&gone>=Fades);
        // It may be put away: read long enough.
        public bool Ready=>Since>=Least;
        // 0 to 1, coming and going.
        public float Seen=>Since<0?0:Read?1-UiMotion.Unit(gone/Fades):UiMotion.Unit(Since/Fades);
        public bool Done=>Read&&gone>=Fades;
        public void Begin(){if(Since<0)Since=0;}
        // Building the first scene takes long frames; none of them counts as time to read.
        public void Step(float dt,bool confirmed)
        {
            if(Since<0||!(dt>0))return;dt=System.Math.Min(dt,.1f);if(Read){gone+=dt;return;}
            Since+=dt;if(confirmed&&Ready)Read=true;
        }
        public static string Title(bool korean)=>korean?"플레이 전에 꼭 읽어 주세요":"Please read before you play";
        public static readonly int Parts=3;
        public static string Heading(int part,bool korean)=>part==0?korean?"교통사고 묘사 주의":"Traffic accidents":part==1?korean?"게임은 게임일 뿐입니다":"A game is only a game":korean?"몸이 불편할 때는 쉬어 주세요":"Take a break when you feel unwell";
        public static string Text(int part,bool korean)=>part==0?
            korean?"이 게임에는 현실적인 운전 경험을 위해 현실적인 교통사고 묘사가 포함되어 있습니다. 교통사고와 관련된 트라우마가 있으신 분은 플레이를 자제해 주시기 바랍니다.":"For a realistic driving experience this game shows traffic accidents realistically. If you have been through a trauma related to traffic accidents, please refrain from playing."
            :part==1?korean?"게임 속 운전은 현실과 많이 다릅니다. 게임에서 한 운전이나 행동을 실제 도로에서 절대 따라 하지 마세요. 실제 운전에서는 교통 법규를 지키고 안전하게 운전해 주세요.":"Driving in this game is very different from reality. Never imitate on a real road what you do here. When you really drive, follow the traffic rules and drive safely."
            :korean?"플레이 중 불안하거나 어지러우면 바로 멈추고 충분히 쉬어 주세요.":"If you feel anxious or dizzy while playing, stop at once and rest.";
    }
}
