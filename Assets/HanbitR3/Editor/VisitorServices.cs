using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
public static partial class GalleryFinish {
 [MenuItem("Hanbit/R3/Fit visitor services")]
 public static void VisitorServices(){
    var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if(!scene.path.EndsWith("HanbitR3.unity")||GameObject.Find("Visitor services"))return;
    group=new GameObject("Visitor services").transform;cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");ball=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
    Material Load(string id)=>AssetDatabase.LoadAssetAtPath<Material>(D+id+".mat");
    var oak=Load("Walnut fins");var board=Load("Deck boards");var trim=Load("Champagne");var gold=Load("Cast gold");
    var metal=Load("Dark bronze");var blue=Load("Viridian");var teal=Load("Museum teal");var warm=Load("Cove");
    var opal=Load("Opal tube");var stone=Load("Travertine");var cream=Load("Ivory ashlar");var black=Load("Truss charcoal");
    var clay=M("Terracotta","B45033",.19f);var fern=M("Juniper","578873",.2f);var paper=M("Vellum","F1DEAE",.27f);
    Material[] palette={blue,clay,fern,paper,trim};
    void Plaque(string id,Vector3 p,float w,float h,float yaw=0,float pitch=0){
       var q=Quaternion.Euler(pitch,yaw,0);
       var ink=new Material(Shader.Find("Unlit/Texture")){name="Visit"+id};
       ink.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(D+"Visit"+id+".png");
       AssetDatabase.CreateAsset(ink,D+"Visit"+id+".mat");
       Add(trim,cube,p,V(w+.057f,h+.057f,.064f),q);
       var r=Panel("Sign "+id,Vector3.zero,w,h,ink);r.transform.SetPositionAndRotation(p+q*Vector3.back*.035f,q);
    }
    // West wall. The service front faces east, toward the main aisle.
    void West(Material m,float x,float y,float z,float d,float h,float w)=>B(m,V(x,y,z),V(d,h,w));
    void Pendant(float x,float z,float y){
       B(metal,V(x,(7.9f+y)/2,z),V(.021f,7.9f-y,.021f));
       B(trim,V(x,y+.14f,z),V(.165f,.22f,.165f));
       B(opal,V(x,y,z),V(.36f,.34f,.36f),0,0,true);
    }
    const float dz=-6.12f;
    West(blue,-13.12f,1.98f,dz,.21f,3.94f,5.36f);
    for(int k=-21;k<=21;k++)West(oak,-12.96f,1.97f,dz+k*.121f,.14f,3.92f,.086f);
    West(metal,-12.91f,3.96f,dz,.84f,.17f,5.49f);
    West(warm,-12.54f,3.865f,dz,.053f,.044f,5.3f);
    Plaque("Desk",V(-12.82f,2.89f,dz),3.93f,.786f,-90);
    Plaque("Map",V(-10.59f,1.49f,-3.082f),1.322f,1.102f,-90);
    West(metal,-10.65f,.477f,-3.082f,.131f,.953f,.752f);
    West(trim,-10.65f,.078f,-3.082f,.567f,.091f,1.021f);
    Block(V(-10.65f,1.031f,-3.082f),V(.562f,2.061f,1.357f));
    Block(V(-13,1.96f,dz),V(.35f,3.92f,5.32f));
    West(metal,-10.93f,.47f,dz,.78f,.93f,4.29f);
    West(blue,-10.49f,.58f,dz,.128f,.85f,4.27f);
    for(int i=-18;i<=18;i++)West(oak,-10.395f,.576f,dz+i*.114f,.08f,.824f,.073f);
    West(stone,-10.87f,1.038f,dz,1.17f,.105f,4.52f);
    foreach(float h in new[]{.14f,.97f})West(warm,-10.36f,h,dz,.046f,.034f,4.29f);
    West(teal,-10.33f,.56f,dz,.04f,.7f,1.32f);
    B(gold,V(-10.28f,.655f,dz),V(.055f,.076f,.076f),0,0,true);
    West(gold,-10.28f,.48f,dz,.054f,.197f,.046f);
    Block(V(-10.87f,.56f,dz),V(1.16f,1.12f,4.52f));
    for(int s=-1;s<=1;s+=2){
       float z=dz+s*1.06f;
       West(black,-10.97f,1.114f,z,.28f,.035f,.29f);
       West(metal,-10.98f,1.28f,z,.06f,.36f,.072f);
       West(black,-10.97f,1.45f,z,.069f,.368f,.618f);
       West(trim,-10.93f,1.45f,z,.013f,.037f,.103f);
       West(black,-11.24f,1.111f,z,.13f,.026f,.421f);
       Pendant(-10.8f,dz+s*1.77f,2.36f);
    }
    for(int j=0;j<4;j++){
       float z=dz-.29f+j*.184f;
       West(palette[j],-10.57f,1.22f,z,.047f,.253f,.158f);
       West(paper,-10.544f,1.27f,z,.007f,.024f,.129f);
    }
    West(trim,-10.54f,1.131f,dz,.142f,.062f,.84f);
    LightAt(V(-11.63f,2.66f,dz),5,1.54f,new Color(1,.84f,.64f));
    // Miniature casts are scaled copies of the three exhibit meshes.
    void Cast(int n,Vector3 p,float width){
       var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/HanbitR3/Exhibit/"+new[]{"Tyrannosaurus","diplodocus","argentinosaurus"}[n]+".asset");
       var q=Quaternion.Euler(0,-90,0);float size=width/mesh.bounds.size.x;
       var cast=new GameObject("Replica "+mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
       cast.transform.SetParent(group,false);cast.transform.localScale=Vector3.one*size;
       cast.transform.SetPositionAndRotation(p-q*V(mesh.bounds.center.x,mesh.bounds.min.y,mesh.bounds.center.z)*size,q);
       cast.GetComponent<MeshFilter>().sharedMesh=mesh;cast.GetComponent<MeshRenderer>().sharedMaterial=n==0?clay:n==1?fern:trim;
       B(blue,p-Vector3.up*.024f,V(.31f,.048f,width+.052f));
    }
    Cast(1,V(-10.86f,1.143f,dz-1.76f),.64f);
    const float shop=1.96f;
    West(blue,-13.04f,1.76f,shop,.32f,3.52f,7.54f);
    West(board,-12.79f,3.59f,shop,1.06f,.15f,7.71f);
    West(warm,-12.29f,3.497f,shop,.055f,.046f,7.61f);
    Plaque("Store",V(-12.59f,3.024f,shop),3.81f,.762f,-90);
    Block(V(-12.79f,1.75f,shop),V(.97f,3.5f,7.68f));
    for(int j=-2;j<=2;j++){
       float z=shop+j*1.49f;
       West(oak,-12.58f,.37f,z,.69f,.72f,1.468f);
       West(trim,-12.223f,.52f,z,.05f,.039f,.28f);
       for(int k=0;k<4;k++){
          float y=.745f+k*.58f;
          West(board,-12.57f,y,z,.696f,.073f,1.5f);
          West(trim,-12.216f,y,z,.018f,.03f,1.5f);
          if(k>0)West(opal,-12.346f,y-.05f,z,.04f,.018f,1.4f);
          if(k==3)continue;
          if(k==2&&j>=-1&&j<=1){Cast(j+1,V(-12.53f,y+.09f,z),1.11f);continue;}
          for(int i=0;i<7;i++){
             var mat=palette[(i+j+7+k)%5];float a=z-.555f+i*.184f;
             if(k==1&&i%2==0){
                B(paper,V(-12.55f,y+.221f,a),V(.232f,.344f,.223f),0,0,true);
                West(blue,-12.55f,y+.079f,a,.243f,.081f,.249f);
             }else if(k!=1){
                float h=.267f+.13f*Abs(Sin(i*3.7f+j));
                West(mat,-12.54f,y+.04f+h*.5f,a,.295f,h,.161f);
                West(trim,-12.384f,y+.088f,a,.014f,.019f,.146f);
                West(cream,-12.384f,y+h-.02f,a,.012f,.029f,.11f);
             }
          }
       }
       West(metal,-12.56f,1.59f,z-.735f,.667f,1.76f,.041f);
    }
    West(metal,-12.56f,1.59f,shop+3.724f,.667f,1.76f,.041f);
    West(teal,-10.68f,.41f,shop,1.016f,.8f,3.72f);
    West(trim,-10.68f,.137f,shop,1.033f,.042f,3.75f);
    West(board,-10.68f,.847f,shop,1.126f,.091f,3.86f);
    Block(V(-10.68f,.47f,shop),V(1.12f,.94f,3.86f));
    for(int j=-1;j<=1;j++){
       float z=shop+j*1.19f;
       Cast(j+1,V(-10.85f,.95f,z),.92f);Pendant(-10.72f,z,2.71f);
       for(int k=0;k<3;k++){
          West(palette[j+1+k],-10.362f,.933f,z+.322f*(k-1),.32f,.069f,.284f);
          West(paper,-10.362f,.974f,z+.322f*(k-1),.048f,.018f,.29f);
       }
    }
    foreach(int side in new[]{-1,1})LightAt(V(-11.54f,2.43f,shop+side*1.92f),5,1.29f,new Color(1,.86f,.68f));
    // Low reading tables with cushioned banquettes. Leave the front aisle and the east portal open.
    Plaque("Lounge",V(0,2.41f,10.062f),3.11f,.622f);
    for(int j=-1;j<=1;j++){
       float x=5.1f*j;
       for(int i=-1;i<=1;i++){
           B(i==0?fern:teal,V(x+i*1.04f,.56f,8.85f),V(1.005f,.105f,.472f));
           B(i==0?teal:fern,V(x+i*1.04f,.832f,9.093f),V(1.005f,.442f,.118f));
       }
       B(metal,V(x,.065f,7.57f),V(.68f,.083f,.53f));
       B(trim,V(x,.31f,7.57f),V(.134f,.55f,.134f));
       B(stone,V(x,.618f,7.57f),V(1.68f,.092f,.73f));
       B(trim,V(x,.554f,7.57f),V(1.62f,.036f,.684f));
       Block(V(x,.34f,7.57f),V(1.68f,.68f,.73f));
       for(int i=0;i<3;i++)B(palette[i],V(x-.39f,.692f+i*.038f,7.54f),V(.29f,.035f,.39f),0,i*11);
       B(blue,V(x+.36f,.81f,7.59f),V(.218f,.343f,.218f),0,0,true);
       for(int i=0;i<7;i++){
           float a=i*2.4f;
           Add(fern,ball,V(x+.36f+Sin(a)*.095f,1.03f,7.59f+Cos(a)*.091f),V(.077f,.246f,.03f)/ball.bounds.size.x,Quaternion.Euler(0,a*Rad2Deg,38));
       }
    }
    void Stand(string id,float x,float z){
       Vector3 o=V(x,0,z);
       B(metal,o+V(0,.072f,0),V(1.44f,.12f,.578f));
       B(blue,o+V(0,.46f,0),V(1.26f,.76f,.372f));
       for(int i=-6;i<=6;i++)B(oak,o+V(.094f*i,.48f,-.229f),V(.071f,.64f,.039f));
       B(warm,o+V(0,.811f,-.234f),V(1.25f,.024f,.031f));
       Plaque(id,o+V(0,1.207f,0),1.76f,.751f,0,32);
       Block(o+V(0,.623f,0),V(1.8f,1.24f,.616f));
    }
    Stand("Rex",-5.77f,-4.26f);Stand("Diplo",6.1f,15.13f);Stand("Titan",-5.6f,29.25f);
    // The fossil route starts beyond the two open leaves.
    Material Port(string id)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/HanbitR3/Portico/"+id+".mat");
    var lime=Port("Limestone");var gilt=Port("Gilt");var sandstone=Port("Travertine");
    for(int i=0;i<34;i++){
        float a=i*PI/34,b=(i+1)*PI/34;
        Vector3 Arc(float theta,float z,float depth)=>V((2.29f+depth)*Cos(theta),2.36f+(1.11f+depth)*Sin(theta),z);
        Line(gilt,Arc(a,-23.65f,0),Arc(b,-23.65f,0),.057f);
        Line(opal,Arc(a,-23.61f,-.062f),Arc(b,-23.61f,-.062f),.03f);
        Line(sandstone,Arc(a,-22.095f,.065f),Arc(b,-22.095f,.065f),.142f);
        if(i%3==0)Line(lime,Arc(a,-22.13f,.02f),Arc(a,-22.65f,.02f),.072f);
    }
    foreach(int side in new[]{-1,1}){
       float x=side*2.72f;
       // A bronze cage and swept hood frame each lantern.
       foreach(float h in new[]{1.825f,2.383f})B(gilt,V(x,h,-23.938f),V(.425f,.055f,.385f));
       for(int j=0;j<5;j++)B(metal,V(x,2.438f+j*.044f,-23.94f),V(.45f-j*.076f,.047f,.409f-j*.065f));
       foreach(int k in new[]{-1,1})B(metal,V(x+.157f*k,2.109f,-24.104f),V(.031f,.531f,.038f));
       B(gilt,V(x,2.68f,-23.94f),V(.113f,.14f,.113f),0,0,true);
       B(blue,V(1.635f*side,1.64f,-22.756f),V(.129f,2.68f,.19f),0,42*side);
       B(gilt,V(1.589f*side,1.64f,-22.88f),V(.032f,2.65f,.044f));
       B(gilt,V(1.743f*side,1.366f,-22.981f),V(.045f,.64f,.046f));
       foreach(float y in new[]{1.086f,1.651f})B(gilt,V(1.743f*side,y,-22.915f),V(.066f,.065f,.171f));
       for(int j=0;j<3;j++){
          float xx=side*(2.36f+.41f*j);
          B(metal,V(xx,.324f,-25.598f),V(.252f,.135f,.142f));
          B(opal,V(xx,.332f,-25.679f),V(.164f,.086f,.037f));
       }
       LightAt(V(side*2.45f,.63f,-25.96f),1.93f,1.16f,new Color(1,.628f,.25f));
       if(side==1)for(int j=0;j<3;j++)B(gilt,V(0,.083f+.1f*j,-26.903f+.38f*j),V(7.55f-j*.41f,.014f,.016f));
       // Faceted banner tails and gold finials.
       B(gilt,V(side*4.94f,4.317f,-25.202f),V(1.32f,.08f,.082f));
       foreach(int k in new[]{-1,1}){
           B(gilt,V(side*4.94f+.661f*k,4.317f,-25.202f),V(.13f,.13f,.13f),0,0,true);
           B(gilt,V(side*4.94f+.18f*k,2.383f,-25.22f),V(.411f,.042f,.056f),-k*26);
       }
    }
    Plaque("CaveIn",V(.92f,2.363f,-21.737f),1.89f,.378f);
    foreach(int side in new[]{-1,1})B(metal,V(.92f+.68f*side,2.928f,-21.737f),V(.038f,.811f,.038f));
    Plaque("Entry",V(0,2.98f,-23.758f),2.41f,.482f);
    LightAt(V(0,2.83f,-22.37f),4.87f,1.31f,new Color(1,.791f,.474f));
    var attendant=new GameObject("Guest services host",typeof(MeshFilter),typeof(MeshRenderer));
    const string host="Assets/HanbitR3/Exhibit/woman-with-long-black-hair";
    attendant.transform.SetParent(group,false);
    attendant.transform.SetPositionAndRotation(V(-11.82f,.011f,dz),Quaternion.Euler(0,90,0));
    attendant.transform.localScale=Vector3.one*1.692f;
    attendant.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(host+".asset");
    var uniform=new Material(AssetDatabase.LoadAssetAtPath<Material>(host+".mat"));
    uniform.SetColor("_Tint",new Color(.12f,.49f,.51f));AssetDatabase.CreateAsset(uniform,D+"Host uniform.mat");
    attendant.GetComponent<MeshRenderer>().sharedMaterial=uniform;
    Block(V(-11.82f,.838f,dz),V(.45f,1.68f,.55f));
    // Directory faces the approach and stands clear of the workstation.
    foreach(int side in new[]{-1,1})B(metal,V(side*.86f,3.228f,-23.757f),V(.038f,.51f,.044f));
    var straw=Port("Wicker");var yellow=Port("Ochre");var glass=Port("Smoked");var dark=Port("Steel");
    var coach=V(-6.71f,0,-27.37f);
    foreach(int side in new[]{-1,1}){
       B(dark,coach+V(0,1.29f,side*2.35f),V(2.27f,.084f,.039f));
       B(dark,coach+V(0,1.83f,side*2.264f),V(.047f,.89f,.03f));
       B(yellow,coach+V(0,2.265f,side*2.321f),V(2.24f,.196f,.13f));
       for(int j=0;j<3;j++)B(dark,coach+V(0,.63f+j*.098f,side*2.359f),V(1.24f,.059f,.034f));
       B(dark,coach+V(side*1.182f,.97f,0),V(.032f,.071f,4.64f));
       B(yellow,coach+V(side*1.126f,2.114f,0),V(.043f,.056f,4.64f));
       B(dark,coach+V(side*1.184f,1.301f,0),V(.029f,.057f,4.64f));
       foreach(int end in new[]{-1,1}){
          B(cream,coach+V(side*1.304f,.448f,end*1.49f),V(.071f,.457f,.457f),0,0,true);
          B(dark,coach+V(side*1.341f,.448f,end*1.49f),V(.039f,.229f,.229f),0,0,true);
          B(opal,coach+V(side*.875f,.815f,end*2.351f),V(.296f,.151f,.045f));
       }
       Line(dark,coach+V(side*1.1f,2.06f,1.91f),coach+V(side*1.385f,1.99f,2.19f),.05f);
       B(dark,coach+V(side*1.385f,1.845f,2.19f),V(.157f,.334f,.117f));
       B(glass,coach+V(side*1.385f,1.845f,2.123f),V(.122f,.3f,.031f));
    }
    // Interlaced bent twigs continue down to the stone bedding.
    var nest=V(4.55f,.72f,-27.43f);
    for(int j=0;j<11;j++){
       float r=.73f+j*.029f;
       Vector3 Twig(float a)=>nest+V((r+.037f*Sin(a*7+j))*Cos(a),-.441f+.049f*j+.037f*Sin(8*a+j*2),(.74f*r+.03f*Cos(6*a+j))*Sin(a));
       for(int k=0;k<32;k++)Line(j%3==1?board:straw,Twig(k*PI/16),Twig((k+1)*PI/16),.054f);
    }
    for(int i=0;i<9;i++){
       float a=PI*i/8;
       B(sandstone,nest+V(.876f*Cos(a),-.585f,-.59f*Sin(a)),V(.65f,.391f,.54f),i*17,0,true);
    }
    // Use a small faceted bud mesh for the bedding plants.
    var bud=new Mesh();var pv=new System.Collections.Generic.List<Vector3>();var tri=new System.Collections.Generic.List<int>();
    for(int r=0;r<=5;r++)for(int k=0;k<8;k++){
       float a=k*PI/4,h=r*PI/5;
       pv.Add(V(Cos(a)*Sin(h),Cos(h),Sin(a)*Sin(h))*.5f);
       if(r==0)continue;
       int i=r*8+k,j=r*8+(k+1)%8;
       tri.AddRange(new[]{i-8,j-8,i,j-8,j,i});
    }
    bud.SetVertices(pv);bud.SetTriangles(tri,0);bud.RecalculateNormals();
    ball=bud;
    var purple=M("Verbena","9460C0",.21f);
    var leaf=M("Garden leaf","537B20",.17f);
    var rng=new System.Random(245);
    float R()=>(float)rng.NextDouble();
    foreach(int side in new[]{-1,1}){
       for(int j=0;j<29;j++){
           float x=side*(3.29f+R()*2.15f),z=side>0?-28.34f-R()*.28f:-27.28f-R()*.54f;
           Vector3 p=V(x,.245f+.15f*R(),z);
           Line(leaf,V(x,.025f,z),p,.026f);
           for(int k=0;k<4;k++){
              float a=(k*90+j*24)*Deg2Rad;
              B(k==0?paper:purple,p+V(.063f*Cos(a),.035f*Sin(a),.041f*Sin(a)),V(.111f,.098f,.091f),0,0,true);
           }
           for(int k=0;k<3;k++)Add(leaf,ball,p-V(0,.151f,0),V(.103f,.5f,.072f)/ball.bounds.size.x,Quaternion.Euler(0,k*120+j*31,46));
       }
    }
    Flush("Welcome");Object.DestroyImmediate(bud);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 }
}
