// CMU Graphics Lab Motion Capture Database, NSF #0196217.
// Right wrist Y/X/Z, elbow height and index-base height relative to wrist.
// Run node Tools/FieldCapture.cjs from project root to regenerate from BVH.
namespace DigLab {
internal static class FieldCapture {
    internal struct Sample {
        internal float rise,side,depth,elbow,tilt;
        internal Sample(float y,float x,float z,float e,float t){
            rise=y;side=x;depth=z;elbow=e;tilt=t;
        }
    }
    static readonly Sample[] Hammer={
        new Sample(0.00721f,0.00000f,0.00000f,0.00000f,0.14821f),
        new Sample(0.00000f,-0.12736f,0.02557f,0.09114f,0.20517f),
        new Sample(0.04035f,-0.24336f,-0.03348f,0.20452f,0.24421f),
        new Sample(0.16539f,-0.30875f,-0.10947f,0.34708f,0.27981f),
        new Sample(0.26800f,-0.30650f,-0.24053f,0.47257f,0.33127f),
        new Sample(0.37125f,-0.25160f,-0.35157f,0.58807f,0.38740f),
        new Sample(0.47860f,-0.15786f,-0.45273f,0.64347f,0.46904f),
        new Sample(0.58923f,-0.02944f,-0.57520f,0.56621f,0.56997f),
        new Sample(0.70607f,0.12048f,-0.67917f,0.46763f,0.65571f),
        new Sample(0.81450f,0.25803f,-0.75782f,0.40530f,0.73405f),
        new Sample(0.90281f,0.37271f,-0.83394f,0.31922f,0.81749f),
        new Sample(0.97143f,0.48813f,-0.89703f,0.19797f,0.88554f),
        new Sample(1.00000f,0.59189f,-0.94706f,0.08443f,0.92780f),
        new Sample(0.95820f,0.65975f,-0.97443f,-0.03336f,0.95589f),
        new Sample(0.85682f,0.68396f,-0.95083f,-0.14169f,1.00000f),
        new Sample(0.73662f,0.69125f,-0.86659f,-0.16280f,0.96385f),
        new Sample(0.59482f,0.67983f,-0.75956f,-0.13948f,0.90782f),
        new Sample(0.42513f,0.60443f,-0.68453f,-0.16946f,0.79987f),
        new Sample(0.27454f,0.47939f,-0.59753f,-0.26059f,0.66235f),
        new Sample(0.17842f,0.33287f,-0.44519f,-0.35653f,0.42705f),
        new Sample(0.12472f,0.19228f,-0.25062f,-0.35006f,0.18586f),
        new Sample(0.09959f,0.08533f,-0.05046f,-0.19036f,0.00000f),
        new Sample(0.00740f,-0.00056f,0.00058f,0.00091f,0.14816f)
    };
    static readonly Sample[] Wipe={
        new Sample(-1.00000f,0.63507f,-0.62685f,-1.00000f,0.38124f),
        new Sample(-0.95419f,0.71569f,-0.42663f,-0.93730f,0.02024f),
        new Sample(-0.86809f,0.80281f,-0.20316f,-0.84824f,-0.09498f),
        new Sample(-0.74718f,0.88787f,0.04387f,-0.72484f,-0.09681f),
        new Sample(-0.62029f,0.94667f,0.23739f,-0.59622f,-0.57267f),
        new Sample(-0.47983f,0.97990f,0.42249f,-0.45541f,-0.81981f),
        new Sample(-0.32801f,0.99942f,0.57907f,-0.30464f,-0.76339f),
        new Sample(-0.16989f,1.00000f,0.71876f,-0.14395f,-0.82928f),
        new Sample(-0.02885f,0.97339f,0.81369f,-0.00532f,-0.94152f),
        new Sample(0.15348f,0.95709f,0.92964f,0.18755f,-0.98636f),
        new Sample(0.31324f,0.88408f,0.98811f,0.35399f,-1.00000f),
        new Sample(0.44205f,0.79665f,1.00000f,0.48503f,-0.90534f),
        new Sample(0.57889f,0.69177f,0.99102f,0.62462f,-0.58655f),
        new Sample(0.69726f,0.58340f,0.95820f,0.74445f,-0.53190f),
        new Sample(0.80708f,0.43077f,0.88660f,0.85064f,-0.39241f),
        new Sample(0.90525f,0.27333f,0.78494f,0.94555f,-0.24546f),
        new Sample(0.94701f,0.10996f,0.67848f,0.97800f,-0.02842f),
        new Sample(0.97090f,-0.02503f,0.57556f,0.98639f,0.04501f),
        new Sample(0.99974f,-0.17245f,0.42963f,1.00000f,0.13705f),
        new Sample(1.00000f,-0.32337f,0.27565f,0.97823f,0.28121f),
        new Sample(0.93996f,-0.50412f,0.08231f,0.89263f,0.40538f),
        new Sample(0.87253f,-0.63799f,-0.08539f,0.80137f,0.49715f),
        new Sample(0.80946f,-0.75410f,-0.26482f,0.70679f,0.60716f),
        new Sample(0.72241f,-0.85744f,-0.43128f,0.58954f,0.70872f),
        new Sample(0.60494f,-0.92334f,-0.56227f,0.44689f,0.83448f),
        new Sample(0.47465f,-0.97217f,-0.70063f,0.29800f,0.90139f),
        new Sample(0.31902f,-1.00000f,-0.82503f,0.13715f,0.90867f),
        new Sample(0.17924f,-0.97092f,-0.88598f,-0.01265f,0.90973f),
        new Sample(0.02565f,-0.91651f,-0.92671f,-0.16410f,0.95677f),
        new Sample(-0.13701f,-0.83918f,-0.96999f,-0.31214f,1.00000f),
        new Sample(-0.28625f,-0.73413f,-1.00000f,-0.44398f,0.97670f),
        new Sample(-0.43321f,-0.60824f,-0.99939f,-0.56939f,0.90480f),
        new Sample(-0.57377f,-0.46165f,-0.97717f,-0.67891f,0.89768f),
        new Sample(-0.68123f,-0.28837f,-0.91305f,-0.75900f,0.85040f),
        new Sample(-0.77209f,-0.11828f,-0.87064f,-0.82318f,0.86083f),
        new Sample(-0.90114f,0.05888f,-0.88061f,-0.91045f,0.75786f),
        new Sample(-0.94283f,0.23908f,-0.76271f,-0.93831f,0.58268f),
        new Sample(-0.98117f,0.43065f,-0.70261f,-0.97358f,0.43107f),
        new Sample(-1.00000f,0.63507f,-0.62685f,-1.00000f,0.38124f)
    };
    internal static Sample Read(bool brush,float phase){
        var data=brush?Wipe:Hammer;
        float f=UnityEngine.Mathf.Clamp01(phase)*(data.Length-1);
        int i=System.Math.Min((int)f,data.Length-2);
        var a=data[i];var b=data[i+1];float t=f-i;
        return new Sample(a.rise+(b.rise-a.rise)*t,a.side+(b.side-a.side)*t,
            a.depth+(b.depth-a.depth)*t,a.elbow+(b.elbow-a.elbow)*t,a.tilt+(b.tilt-a.tilt)*t);
    }
}
}
