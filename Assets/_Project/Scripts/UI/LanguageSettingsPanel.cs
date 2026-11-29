using UnityEngine;
using UnityEngine.UI;

namespace FitQuest
{
    public class LanguageSettingsPanel : MonoBehaviour
    {
        private GameController controller;
        private Text title, language, note, sound, close;
        private Button[] languageButtons;
        private static readonly string[] codes={"ko","en","ja"};
        private static readonly string[] names={"한국어","English","日本語"};
        public static LanguageSettingsPanel Create(Transform canvas, GameController controller)
        {
            var root=Box("LanguageSettings",canvas,Vector2.zero,Vector2.one,new Color(0,0,0,.88f));
            var panel=root.gameObject.AddComponent<LanguageSettingsPanel>();panel.controller=controller;
            // Safe Area 안쪽에 설정 컨트롤을 배치한다.
            var safe=Box("SafeArea",root.transform,Vector2.zero,Vector2.one,Color.clear);
            safe.gameObject.AddComponent<SafeArea>();
            var body=Box("Body",safe.transform,new Vector2(.05f,.13f),new Vector2(.95f,.88f),AdventureUI.Surface);
            panel.title=Label(body.transform,.84f,.98f,28);
            panel.language=Label(body.transform,.73f,.84f,22);
            panel.languageButtons=new Button[3];
            for(int i=0;i<3;i++)
            {
                string code=codes[i];
                var button=Button(body.transform,.60f-i*.12f,.70f-i*.12f,out var text);
                button.name="Language_"+code;text.text=names[i];
                button.onClick.AddListener(()=>{controller.SetLanguage(code);panel.Refresh();});
                panel.languageButtons[i]=button;
            }
            var soundButton=Button(body.transform,.16f,.24f,out panel.sound);
            soundButton.onClick.AddListener(()=>{controller.Data.Settings.SoundEnabled=!controller.Data.Settings.SoundEnabled;controller.Persist();panel.Refresh();});
            panel.note=Label(body.transform,.08f,.15f,14);
            var healthButton=Button(body.transform,.26f,.34f,out var healthLabel);
            healthButton.name="HealthConnection";
            healthLabel.text=LocalizationService.Text("connect_health");
            healthButton.onClick.AddListener(()=>{root.gameObject.SetActive(false);canvas.GetComponent<GameView>().Interface.ShowHealthExplanation();});
            var closeButton=Button(body.transform,.005f,.075f,out panel.close);
            closeButton.onClick.AddListener(()=>root.gameObject.SetActive(false));
            panel.Refresh();return panel;
        }
        public void Refresh()
        {
            foreach(var label in GetComponentsInChildren<Text>(true)) label.font=LocalizationService.Font;
            foreach(var button in GetComponentsInChildren<Button>(true))if(button.name=="HealthConnection")button.GetComponentInChildren<Text>().text=LocalizationService.Text("connect_health");
            title.text=LocalizationService.Text("SET");language.text=LocalizationService.Text("language");
            note.text=LocalizationService.Text("settings_note");close.text=LocalizationService.Text("close");
            sound.text=LocalizationService.Text("sound",LocalizationService.Text(controller.Data.Settings.SoundEnabled?"on":"off"));
            for(int i=0;i<3;i++)languageButtons[i].GetComponent<Image>().color=codes[i]==LocalizationService.Language?AdventureUI.C("B9D8C2"):AdventureUI.C("E4EBDD");
        }
        private static Image Box(string name,Transform parent,Vector2 min,Vector2 max,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));var rect=go.GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>();image.color=color;return image;
        }
        private static Text Label(Transform parent,float min,float max,int size)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=new Vector2(.05f,min);rect.anchorMax=new Vector2(.95f,max);rect.offsetMin=rect.offsetMax=Vector2.zero;
            var text=go.GetComponent<Text>();text.font=LocalizationService.Font;text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.color=AdventureUI.Ink;text.raycastTarget=false;
            text.resizeTextForBestFit=true;text.resizeTextMinSize=12;text.resizeTextMaxSize=size;return text;
        }
        private static Button Button(Transform parent,float min,float max,out Text text)
        {
            var image=Box("Button",parent,new Vector2(.08f,min),new Vector2(.92f,max),AdventureUI.C("E4EBDD"));
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;text=Label(image.transform,0,1,22);return button;
        }
    }
}
