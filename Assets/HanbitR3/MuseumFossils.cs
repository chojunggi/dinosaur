using UnityEngine;
using DigLab;
namespace HanbitPlans {
public sealed partial class MuseumVisit {
    readonly Transform[] fossils=new Transform[3];
    readonly Mesh[] fossilMeshes=new Mesh[3];
    bool fossilError;

    void BuildFossils(){
        for(int i=0;i<3;i++){
            float x=stands[i].localPosition.x;
            Part(gallery,Gold,x,2.28f,.622f,1.16f,.91f,.04f,cube);
            Part(gallery,Deep,x,2.28f,.59f,1.13f,.88f,.045f,cube);
            Part(gallery,Gold,x,1.925f,.55f,.34f,.023f,.03f,cube);
            var root=fossils[i]=Node(gallery,FossilCollection.Names[i],x,i==2?2.211f:2.29f,.405f);
            root.localRotation=Quaternion.Euler(0,0,i==0?23:i==1?-12:0);
            root.localScale=Vector3.one*(i==2?.68f:.62f);
            fossilMeshes[i]=FossilCollection.Build(i,root,palette[Ivory]);
            root.gameObject.SetActive(FossilCollection.Mounted(i));
        }
    }
    void FrameFossils(){
        var cam=walker.eye;
        cam.fieldOfView=38;
        cam.transform.position=gallery.TransformPoint(new Vector3(-1.30f,2.19f,-3.06f));
        cam.transform.LookAt(gallery.TransformPoint(new Vector3(-1.30f,2.24f,.4f)));
    }
    void ToggleFossil(int i){
        if(view!=View.Fossils||!FossilCollection.Has(i))return;
        fossilError=!FossilCollection.Toggle(i);
        fossils[i].gameObject.SetActive(FossilCollection.Mounted(i));
    }
    void FossilPanel(){
        Fill(50,19,1000,65,Deep);Fill(50,82,1000,2,Gold);
        Text(75,25,485,51,"발굴 가방   /   보관 중 "+FossilCollection.InBag+"점",23,Ivory);
        if(Btn(554,29,193,43,"절벽으로 이동",true)){
            Close();UnityEngine.SceneManagement.SceneManager.LoadScene("CliffDig");return;
        }
        if(Btn(759,29,145,43,"기념품")){Open(View.Bag);return;}
        if(Btn(916,29,110,43,"닫기")){Close();return;}
        Fill(50,480,1000,141,Ink);
        Text(76,486,950,42,fossilError?"저장하지 못했어요. 다시 시도해 주세요.":"티라노 홀   /   화석 전시대     ·     절벽에서 수집한 뼈를 전시하거나 가방에 다시 담으세요.",19,Ivory);
        for(int i=0;i<3;i++){
            bool has=FossilCollection.Has(i),mounted=FossilCollection.Mounted(i);
            if(Btn(75+i*320,541,308,59,FossilCollection.Names[i]+"   ·   "+(!has?"미발굴":mounted?"가방에 넣기":"전시하기"),has&&!mounted,has))ToggleFossil(i);
        }
    }
}
}
