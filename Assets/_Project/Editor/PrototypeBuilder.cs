using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace FitQuest.Editor {
 public static class PrototypeBuilder {
  private static Font font;
  [MenuItem("Tools/FitQuest/Generate Prototype")]
  public static void Generate(){
   font=Resources.Load<Font>("Fonts/NotoSansCJKkr-Regular");
   const string balancePath="Assets/_Project/Resources/GameBalance.asset";
   var balance=AssetDatabase.LoadAssetAtPath<GameBalance>(balancePath);if(balance==null){balance=ScriptableObject.CreateInstance<GameBalance>();AssetDatabase.CreateAsset(balance,balancePath);}
   MakeWhiteSprite();
   var hero=MakeSprite("Hero",true);var enemy=MakeSprite("Slime",false);
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var camera=new GameObject("Camera").AddComponent<Camera>();camera.gameObject.AddComponent<AudioListener>();camera.orthographic=true;camera.backgroundColor=new Color(.035f,.055f,.09f);camera.clearFlags=CameraClearFlags.SolidColor;camera.transform.position=new Vector3(0,0,-10);camera.gameObject.tag="MainCamera";
   var controller=new GameObject("GameController").AddComponent<GameController>();controller.Balance=balance;
   var canvas=new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
   var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(540,960);scaler.matchWidthOrHeight=.5f;
   var safe=Rect("SafeArea",canvas.transform,Vector2.zero,Vector2.one);safe.gameObject.AddComponent<SafeArea>();
   var view=canvas.AddComponent<GameView>();view.Controller=controller;
   Panel("Header",safe,new Vector2(0,.85f),Vector2.one,new Color(.08f,.12f,.2f));
   view.Header=Label("HeaderText",safe,new Vector2(.05f,.9f),new Vector2(.78f,.99f),26,TextAnchor.MiddleLeft);
   Button("SET",safe,new Vector2(.8f,.91f),new Vector2(.96f,.97f),view.Settings);
   view.ExperienceBar=Bar("Experience",safe,new Vector2(.05f,.865f),new Vector2(.95f,.88f),new Color(.3f,.8f,1));
   Panel("Arena",safe,new Vector2(.03f,.44f),new Vector2(.97f,.83f),new Color(.08f,.19f,.23f));
   Panel("Ground",safe,new Vector2(.03f,.44f),new Vector2(.97f,.54f),new Color(.13f,.28f,.24f));
   view.Hero=Actor("Hero",safe,new Vector2(.12f,.54f),new Vector2(.37f,.73f),hero);
   view.Enemy=Actor("Monster",safe,new Vector2(.63f,.54f),new Vector2(.88f,.73f),enemy);
   view.PlayerHealthBar=Bar("HeroHealth",safe,new Vector2(.1f,.76f),new Vector2(.4f,.775f),new Color(.35f,.9f,.65f));
   view.MonsterHealthBar=Bar("MonsterHealth",safe,new Vector2(.6f,.76f),new Vector2(.9f,.775f),new Color(1,.4f,.4f));
   view.DamageText=Label("Damage",safe,new Vector2(.1f,.55f),new Vector2(.9f,.65f),30,TextAnchor.MiddleCenter);
   view.Summary=Label("Summary",safe,new Vector2(.05f,.35f),new Vector2(.95f,.43f),22,TextAnchor.MiddleLeft);
   view.Details=Label("Details",safe,new Vector2(.05f,.16f),new Vector2(.95f,.34f),20,TextAnchor.MiddleLeft);
   var mockButton=Button("MOCK +1,000 STEPS",safe,new Vector2(.05f,.095f),new Vector2(.65f,.145f),controller.AddMockSteps);
   mockButton.gameObject.AddComponent<EditorOnlyControl>();
   Button("SYNC",safe,new Vector2(.7f,.095f),new Vector2(.95f,.145f),controller.SyncHealth);
   string[] pages={"Battle","Character","Activity","Quest","Shop"};for(int i=0;i<pages.Length;i++){string page=pages[i];Button(page,safe,new Vector2(i*.2f+.005f,.015f),new Vector2((i+1)*.2f-.005f,.075f),()=>view.Select(page));}
   new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
   // UnityEvent의 런타임 람다는 씬에 직렬화되지 않으므로 버튼 연결을 컴포넌트에 저장한다.
   foreach(var button in canvas.GetComponentsInChildren<Button>()){var binding=button.gameObject.AddComponent<NavigationButton>();binding.View=view;binding.Controller=controller;binding.Action=button.name;}
   PrefabUtility.SaveAsPrefabAsset(view.Hero.gameObject,"Assets/_Project/Prefabs/Hero.prefab");
   PrefabUtility.SaveAsPrefabAsset(view.Enemy.gameObject,"Assets/_Project/Prefabs/Monster.prefab");
   EditorSceneManager.SaveScene(scene,"Assets/_Project/Scenes/Main.unity");
   scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("Bootstrap").AddComponent<Bootstrap>();EditorSceneManager.SaveScene(scene,"Assets/_Project/Scenes/Bootstrap.unity");
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/_Project/Scenes/Bootstrap.unity",true),new EditorBuildSettingsScene("Assets/_Project/Scenes/Main.unity",true)};
   PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.companyName="FitQuest";PlayerSettings.productName="FitQuestRPG";
   AssetDatabase.SaveAssets();Debug.Log("FITQUEST_GENERATED");
  }
  private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max){var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(parent,false);t.anchorMin=min;t.anchorMax=max;t.offsetMin=t.offsetMax=Vector2.zero;return t;}
  private static Image Panel(string name,Transform parent,Vector2 min,Vector2 max,Color color){var image=Rect(name,parent,min,max).gameObject.AddComponent<Image>();image.color=color;return image;}
  private static Text Label(string name,Transform parent,Vector2 min,Vector2 max,int size,TextAnchor anchor){var t=Rect(name,parent,min,max).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=new Color(.9f,.95f,1);t.alignment=anchor;t.text=name;t.raycastTarget=false;return t;}
  private static Button Button(string name,Transform parent,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action){var image=Panel(name,parent,min,max,new Color(.14f,.24f,.34f));var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;var text=Label("Label",image.transform,Vector2.zero,Vector2.one,18,TextAnchor.MiddleCenter);text.text=name;return b;}
  private static Image Bar(string name,Transform parent,Vector2 min,Vector2 max,Color color){var bg=Panel(name,parent,min,max,new Color(.1f,.1f,.15f));var fill=Panel("Fill",bg.transform,Vector2.zero,Vector2.one,color);fill.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/White.png");fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;return fill;}
  private static RectTransform Actor(string name,Transform parent,Vector2 min,Vector2 max,Sprite sprite){var i=Panel(name,parent,min,max,Color.white);i.sprite=sprite;i.preserveAspect=true;return i.rectTransform;}
  private static void MakeWhiteSprite(){
   const string path="Assets/_Project/Art/White.png";
   var texture=new Texture2D(1,1);texture.SetPixel(0,0,Color.white);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
   AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.filterMode=FilterMode.Point;importer.SaveAndReimport();
  }
  private static Sprite MakeSprite(string name,bool hero){string path="Assets/_Project/Art/"+name+".png";var t=new Texture2D(16,16);for(int y=0;y<16;y++)for(int x=0;x<16;x++){bool inside=hero?(x>=4&&x<=11&&y>=1&&y<=14):((x-7)*(x-7)+(y-6)*(y-6)<48);Color c=inside?(hero?(y>9?new Color(.95f,.72f,.45f):new Color(.25f,.55f,.95f)):new Color(.35f,.9f,.55f)):Color.clear;if(inside&&y==10&&(x==6||x==9))c=new Color(.05f,.1f,.15f);t.SetPixel(x,y,c);}t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.spritePixelsPerUnit=16;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);}
 }
}
