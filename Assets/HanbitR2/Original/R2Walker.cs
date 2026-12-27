using UnityEngine;
namespace HanbitPlans {
public sealed class R2Walker : MonoBehaviour {
    public CharacterController player;
    public Camera eye;
    public ReflectionProbe probe;
    float pitch,yaw;
    int stick=-1,look=-1;
    Vector2 start,move;
    Quaternion bodyAtStart,viewAtStart;
    static Vector3 up=Vector3.up;
    static Vector3 P(float x,float h,float z)=>new Vector3(x,h,z);
    void Start(){
        bodyAtStart=player.transform.localRotation;
        viewAtStart=eye.transform.localRotation;
        if(probe && probe.enabled && probe.gameObject.activeInHierarchy && QualitySettings.realtimeReflectionProbes &&
           probe.mode==UnityEngine.Rendering.ReflectionProbeMode.Realtime)probe.RenderProbe();
    }
    public float MoveSpeed {get;set;}=3.4f;
    public void Walk(Vector3 direction,float dt){
        player.Move(Vector3.ClampMagnitude(direction,1)*MoveSpeed*dt);
        player.Move(-up*5*dt);
    }
    // Compose the museum cue with the visitor's drag, without accumulating pitch.
    public void FramePitch(float degrees){
        eye.transform.localRotation=viewAtStart*Quaternion.Euler(pitch+degrees,0,0);
    }
    void Update(){
        var delta=Vector2.zero;
        if(Input.touchCount==0){
            stick=look=-1;move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            if(Input.GetMouseButton(0)||Input.GetMouseButton(1))delta=new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y"))*2;
        }else{
            if(stick<0)move=Vector2.zero;
            foreach(var t in Input.touches){
                if(t.phase==TouchPhase.Began){
                    if(t.position.x<Screen.width*.45f){stick=t.fingerId;start=t.position;}else look=t.fingerId;
                }
                bool end=t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled;
                if(t.fingerId==stick){move=end?Vector2.zero:(t.position-start)/(Screen.height*.13f);if(end)stick=-1;}
                if(t.fingerId==look){delta=t.deltaPosition*130/Screen.height;if(end)look=-1;}
            }
        }
        yaw+=delta.x;pitch=Mathf.Clamp(pitch-delta.y,-80,80);
        player.transform.localRotation=bodyAtStart*Quaternion.Euler(0,yaw,0);eye.transform.localRotation=viewAtStart*Quaternion.Euler(pitch,0,0);
        Walk(player.transform.TransformDirection(P(move.x,0,move.y)),Mathf.Min(.05f,Time.deltaTime));
    }
}
}
