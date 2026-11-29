using UnityEngine;
namespace FitQuest { public class SafeArea : MonoBehaviour { private Rect last; private Vector2 size; private void Update(){Rect r=Screen.safeArea;Vector2 s=new Vector2(Screen.width,Screen.height);if(r==last&&s==size)return;last=r;size=s;var t=(RectTransform)transform;t.anchorMin=r.position/s;t.anchorMax=(r.position+r.size)/s;t.offsetMin=t.offsetMax=Vector2.zero;} } }
