using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    public sealed partial class HikingSettingsHUD
    {
        int awaitingBinding=-1;
        Text[] bindingLabels;
        Text[] touchBindingLabels;
        static readonly string[] TouchBindingNames={"JUMP","CROUCH","USE / DROP","ACTIVATE"};
        static HikingTouchControl.Command TouchDefault(int row) => row==0?HikingTouchControl.Command.Jump:row==1?HikingTouchControl.Command.Crouch:row==2?HikingTouchControl.Command.Use:HikingTouchControl.Command.Activate;
        void ResetControlBindings()
        {
            awaitingBinding=-1;
            HikingBindings.Reset();
            for(int i=0;i<TouchBindingNames.Length;i++)
            {
                PlayerPrefs.DeleteKey("Arunika.Touch."+TouchBindingNames[i]);
                ApplyTouchBinding(TouchBindingNames[i],TouchDefault(i));
            }
            PlayerPrefs.Save();
        }
        void ApplyTouchBinding(string name,HikingTouchControl.Command command)
        {
            foreach(var control in FindObjectsByType<HikingTouchControl>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(control.name==name) { control.command=command; var text=control.GetComponentInChildren<Text>(); if(text!=null) text.text=command.ToString(); }
        }
        void BuildControlSpread()
        {
            foreach(Transform child in controlsPage.transform) child.gameObject.SetActive(false);
            BookText(controlsPage.transform,"GERAK & INTERAKSI",25,new Vector2(-225,278),new Vector2(400,45));
            BookText(controlsPage.transform,"PERANGKAT & SENTUH",25,new Vector2(230,278),new Vector2(400,45));
            bindingLabels=new Text[HikingBindings.Actions.Length];
            for(int i=0;i<bindingLabels.Length;i++)
            {
                int index=i;
                bindingLabels[i]=Button("Binding "+i,controlsPage.transform,Vector2.one*.5f,
                    new Vector2(-225,224-i*35),new Vector2(390,31),HikingBindings.Actions[i]+"   ·   "+HikingBindings.Get(i),()=>awaitingBinding=index);
                StyleBookButton(bindingLabels[i],false);
            }
            BookText(controlsPage.transform,"PC / KEYBOARD ANDROID\nPilih aksi di kiri, lalu tekan tombol baru.\nEsc membatalkan. Konflik tombol ditukar.\n\nOPENXR\nGrip: ambil / lepas\nTrigger: gunakan / pilih\nStick kiri: bergerak\nRay: pilih antarmuka\n\nANDROID\nPilih tombol sentuh di bawah untuk\nmengganti aksi. Perubahan disimpan.",17,
                new Vector2(230,55),new Vector2(370,350)).alignment=TextAnchor.UpperLeft;
            StyleBookButton(Button("Reset bindings",controlsPage.transform,Vector2.one*.5f,new Vector2(230,-155),new Vector2(360,38),"PULIHKAN TOMBOL",ResetControlBindings),false);
            StyleBookButton(Button("Controls return",controlsPage.transform,Vector2.one*.5f,new Vector2(230,-285),new Vector2(360,38),"KEMBALI",OpenPause),true);
            var touchNames=new[]{"JUMP","CROUCH","USE / DROP","ACTIVATE"};
            touchBindingLabels=new Text[touchNames.Length];
            for(int i=0;i<touchNames.Length;i++)
            {
                string name=touchNames[i];
                int row=i;
                var label=Button("Touch remap "+i,controlsPage.transform,Vector2.one*.5f,new Vector2(140+(i%2)*180,-208-(i/2)*32),new Vector2(172,28),(i+1)+": "+((HikingTouchControl.Command)PlayerPrefs.GetInt("Arunika.Touch."+name,(int)TouchDefault(i))),()=>
                {
                    string key="Arunika.Touch."+name;
                    int command=(PlayerPrefs.GetInt(key,(int)(row==0?HikingTouchControl.Command.Jump:row==1?HikingTouchControl.Command.Crouch:row==2?HikingTouchControl.Command.Use:HikingTouchControl.Command.Activate))+1);
                    if(command>(int)HikingTouchControl.Command.Pull) command=(int)HikingTouchControl.Command.Jump;
                    PlayerPrefs.SetInt(key,command); PlayerPrefs.Save();
                    ApplyTouchBinding(name,(HikingTouchControl.Command)command);
                });
                touchBindingLabels[i]=label;
                StyleBookButton(label,false);
            }
        }
        void UpdateBindings()
        {
            if(bindingLabels==null || !controlsPage.activeInHierarchy) { awaitingBinding=-1; return; }
            for(int i=0;i<touchBindingLabels.Length;i++)
            {
                string value=(i+1)+": "+((HikingTouchControl.Command)PlayerPrefs.GetInt("Arunika.Touch."+TouchBindingNames[i],(int)TouchDefault(i))).ToString();
                if(touchBindingLabels[i].text!=value) touchBindingLabels[i].text=value;
            }
            if(awaitingBinding>=0 && Keyboard.current!=null)
                foreach(var key in Keyboard.current.allKeys)
                    if(key.wasPressedThisFrame)
                    {
                        if(key.keyCode!=Key.Escape) HikingBindings.Set(awaitingBinding,key.keyCode);
                        awaitingBinding=-1; break;
                    }
            for(int i=0;i<bindingLabels.Length;i++)
            {
                string value=HikingBindings.Actions[i]+"   ·   "+(awaitingBinding==i?"TEKAN TOMBOL…":HikingBindings.Get(i).ToString());
                if(bindingLabels[i].text!=value) bindingLabels[i].text=value;
            }
        }
    }
}
