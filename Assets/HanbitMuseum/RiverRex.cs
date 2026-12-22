using UnityEngine;

namespace HanbitMuseum
{
    public sealed partial class RiverVisit
    {
        // Shape ranges in OliveRex: idle 0..23, stride 24..33, call 34..45, bite 46..55.
        const int IdleCount=24;
        readonly float[] weights=new float[56];
        readonly Vector3[] route={
            new Vector3(-7.8f,.029f,14.85f),new Vector3(-5,.029f,17.2f),
            new Vector3(3,.029f,17.2f),new Vector3(3,.029f,14.85f)
        };
        int waypoint;
        float stride,walkWeight,biteTime,callTime,noticeUntil;
        string notice;
        AudioSource voice,steps;
        Vector3 stop;
        public bool Walking { get; private set; }
        public bool Feeding { get; private set; }
        public bool Calling { get; private set; }
        public string Message => Feeding ? (biteTime<=0 ? "티라노가 먹이를 보러 와요" :
            biteTime<1.1f ? "먹이를 받아요" : "냠냠!") : Time.time<noticeUntil ? notice : null;

        void BuildActions()
        {
            var clips=Load<GameObject>("MuseumTour").GetComponent<DinoPark.Park>().clips;
            var source=Part("한강 티라노 소리");
            AudioSource Sound(int i,float volume)
            {
                var a=source.AddComponent<AudioSource>();
                a.clip=clips[i];
                a.playOnAwake=false;
                a.spatialBlend=.65f;
                a.minDistance=6;
                a.maxDistance=45;
                a.volume=volume;
                return a;
            }
            voice=Sound(0,.72f);
            steps=Sound(4,.27f);
            BuildHands();
        }
        public void Mute(bool quiet) { voice.mute=steps.mute=quiet; }

        void StopActions()
        {
            Walking=Calling=Feeding=false;
            biteTime=callTime=walkWeight=reach=0;
            noticeUntil=0;
            food.gameObject.SetActive(false);
            voice.Stop();
            steps.Stop();
        }

        public void ToggleWalk()
        {
            if(Feeding) return;
            bool start=!Walking;
            StopActions();
            Walking=start;
            waypoint=rex.transform.position.x<-7.6f ? 1 : 0;
        }

        public void ToggleRoar()
        {
            if(Feeding) return;
            bool start=!Calling;
            StopActions();
            if(!start) return;
            Calling=true;
            voice.transform.position=rex.transform.position;
            voice.Play();
        }

        void Tell(string line)
        {
            notice=line;
            noticeUntil=Time.time+2.5f;
        }

        Vector3 Visitor
        {
            get { var p=view.transform.position; p.y=.029f; return p; }
        }

        public void ToggleFood()
        {
            if(Feeding) { StopActions(); return; }
            if(height>0 || view.transform.position.y>Eye+.1f)
            {
                Tell("산책로로 내려와서 먹이를 주세요");
                return;
            }
            var eye=Visitor;
            var pos=rex.transform.position;
            // Search the clear area for a stance facing the player. Leave room for the tail.
            float best=float.MaxValue;
            for(int i=0;i<72;i++)
            {
                var p=eye+Quaternion.Euler(0,i*5,0)*(pos-eye).normalized*7.6f;
                p.x=Mathf.Clamp(p.x,-21.4f,3.6f);
                p.z=Mathf.Clamp(p.z,14.1f,17.6f);
                float distance=Vector3.Distance(p,eye);
                if(distance<7.25f || Vector3.Dot(pos-eye,p-eye)<0) continue;
                // Avoid crossing the viewer when choosing a diagonal approach.
                var path=p-pos;
                float u=Mathf.Clamp01(Vector3.Dot(eye-pos,path)/Mathf.Max(path.sqrMagnitude,.001f));
                if(Vector3.Distance(eye,pos+path*u)<Mathf.Min(6.8f,(pos-eye).magnitude)-.01f) continue;
                float cost=(p-pos).magnitude+5*Mathf.Abs(distance-7.6f);
                if(cost>=best) continue;
                best=cost;
                stop=p;
            }
            if(best==float.MaxValue)
            {
                Tell("티라노가 보이는 넓은 곳으로 이동해 주세요");
                return;
            }
            StopActions();
            ClearInput();
            Feeding=true;
            food.gameObject.SetActive(true);
            UpdateHands(0);
        }

        void Pose(int start,int count,float frame,float strength,bool loop=false)
        {
            float phase=loop?Mathf.Repeat(frame,count):Mathf.Clamp(frame,0,count-1);
            int i=(int)phase;
            float blend=phase-i;
            weights[start+i]+=strength*(1-blend);
            weights[start+(i+1)%count]+=strength*blend;
        }

        void AnimateRex(float dt)
        {
            var t=rex.transform;
            float travel=0;
            if(Walking || (Feeding && biteTime==0))
            {
                var target=Walking ? route[waypoint] : stop;
                var d=target-t.position;
                bool arrived=d.magnitude<.04f;
                if(Walking && arrived) waypoint=(waypoint+1)%route.Length;
                var dir=Feeding ? Visitor-t.position : d;
                if(dir.sqrMagnitude>.0001f)
                {
                    var rot=Quaternion.Euler(0,Mathf.Atan2(dir.z,-dir.x)*Mathf.Rad2Deg,0);
                    var next=Quaternion.RotateTowards(t.rotation,rot,dt*65);
                    var p=Vector3.MoveTowards(t.position,target,dt*(Feeding?2.75f:1.75f));
                    // Step clear before swinging the head toward a nearby visitor.
                    if(Feeding && (Visitor-t.position).sqrMagnitude<6.7f*6.7f)
                        next=t.rotation;
                    else if(Quaternion.Angle(next,rot)>20 || arrived) p=t.position;
                    if(Walking && Overlaps(Quaternion.Inverse(next)*(Visitor-p)))
                    {
                        Walking=false;
                        Tell("티라노가 멈췄어요. 옆으로 비켜 주세요");
                    }
                    else
                    {
                        travel=(p-t.position).magnitude+Quaternion.Angle(t.rotation,next)*.012f;
                        t.SetPositionAndRotation(p,next);
                        if(Feeding && arrived && Quaternion.Angle(next,rot)<1) biteTime=.001f;
                    }
                }
            }
            if(Feeding)
            {
                if(biteTime>0) biteTime+=dt;
                var aim=Vector3.Lerp(t.position+Vector3.up*2.8f,
                    t.TransformPoint(-5.25f,1.48f,0),Mathf.Clamp01(biteTime*2));
                var cam=view.transform;
                cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(aim-cam.position),1-Mathf.Exp(-6*dt));
                yaw=cam.eulerAngles.y;
                pitch=Mathf.DeltaAngle(0,cam.eulerAngles.x);
                if(biteTime>=2.25f) { StopActions(); Tell("티라노가 먹이를 먹었어요!"); }
            }
            voice.transform.position=t.position;
            int beat=(int)(stride*2);
            stride+=travel/4.4f;
            if((int)(stride*2)!=beat) steps.Play();
            walkWeight=Mathf.MoveTowards(walkWeight,travel>0?1:0,dt*4);
            idleClock+=dt*(Time.time<petUntil ? 1.45f : 1);
            System.Array.Clear(weights,0,weights.Length);
            float special=0;
            if(Calling)
            {
                callTime+=dt;
                float u=Mathf.Clamp01(callTime/Mathf.Clamp(voice.clip ? voice.clip.length : 3f,2.4f,5));
                special=Mathf.Clamp01(Mathf.Min(u,1-u)*8);
                Pose(34,12,u*11,special);
                if(u>=1 && !voice.isPlaying) Calling=false;
            }
            else if(biteTime>0)
            {
                special=Mathf.Clamp01(Mathf.Min(biteTime,2.25f-biteTime)*3);
                Pose(46,10,Mathf.Min(biteTime*6,(2.25f-biteTime)*7),special);
            }
            Pose(24,10,stride*10,walkWeight*(1-special),true);
            Pose(0,IdleCount,idleClock*2,(1-walkWeight)*(1-special),true);
            for(int i=0;i<weights.Length;i++)
                if(!Mathf.Approximately(rex.GetBlendShapeWeight(i),weights[i]*100))
                    rex.SetBlendShapeWeight(i,weights[i]*100);
        }
        static bool Overlaps(Vector3 q) =>
            Mathf.Abs(q.x)<6.35f && Mathf.Abs(q.z)<(Mathf.Abs(q.x)<2.1f?2.15f:1.18f);
    }
}
