using System;
using System.IO;
using UnityEngine;

namespace Club
{
    public sealed partial class ClubGame
    {
        Page settingsOrigin;
        Vector2Int[] displayModes;
        ClubPreferences preferences,preview;
        internal string OptionsPath => slot+".settings.json";
        internal ClubPreferences Applied => preview??preferences;
        float confirmUntil;
        int lastSecond;
        bool inClub,closingShift,discardOnExit;
        float noticeUntil;
        ClubSound sound;

        void StartShell()
        {
            displayModes=ClubDisplay.Modes();
            preferences=ClubPreferences.Read(OptionsPath,displayModes);
            sound=new ClubSound(gameObject);
            ApplyRuntime(preferences);
            if(!Application.isEditor) Application.wantsToQuit+=PrepareExit;
        }

        void ApplyRuntime(ClubPreferences p)
        {
            ClubDisplay.Apply(p.Size,p.fullscreen,p.quality,p.fps);
            sound.Set(p.music,p.effects);
        }

        void Options()
        {
            settingsOrigin=page;
            Navigate(Page.Options);
        }

        void ShowOptions()
        {
            var p=preferences;
            ui.Options(p.music,p.effects,p.sensitivity,displayModes,Array.IndexOf(displayModes,p.Size),
                p.fullscreen,p.quality,p.fps,PreviewOptions,CloseOptions,sound.Listen);
        }

        void CloseOptions()
        {
            if(page!=Page.Options) return;
            sound.Set(preferences.music,preferences.effects);
            Navigate(settingsOrigin);
            ui.FocusControl("options");
        }

        void PreviewOptions(int music,int effects,int sensitivity,int selected,bool fullscreen,int quality,int fps)
        {
            if(page!=Page.Options || selected<0 || selected>=displayModes.Length) return;
            var p=new ClubPreferences(music,effects,sensitivity,displayModes[selected],fullscreen,quality,fps);
            if(!p.Valid) return;
            preview=p;
            try { ApplyRuntime(p); }
            catch(Exception) { FailedOptions(); return; }
            if(preferences.Size==p.Size && preferences.fullscreen==p.fullscreen)
            {
                KeepOptions();
                return;
            }
            confirmUntil=Time.realtimeSinceStartup+15;
            lastSecond=15;
            Navigate(Page.Verify);
        }

        internal void TickOptions(float now)
        {
            if(page!=Page.Verify) return;
            int seconds=Mathf.CeilToInt(confirmUntil-now);
            if(seconds<=0) { RevertOptions(); return; }
            if(seconds!=lastSecond) ui.SecondsLeft(lastSecond=seconds);
        }

        void KeepOptions()
        {
            if(preview==null) return;
            if(page==Page.Verify && Time.realtimeSinceStartup>=confirmUntil) { RevertOptions(); return; }
            // Windows may defer the request until the following frame or reject a mode.
            if(page==Page.Verify && Application.platform==RuntimePlatform.WindowsPlayer &&
                (Screen.width!=preview.width || Screen.height!=preview.height || Screen.fullScreen!=preview.fullscreen))
            {
                FailedOptions();
                return;
            }
            try { preview.Save(OptionsPath); }
            catch(Exception) { FailedOptions(); return; }
            preferences=preview;
            preview=null;
            Navigate(settingsOrigin);
            ui.FocusControl("options");
            ui.Message(T("Настройки сохранены","Settings saved"));
        }

        void FailedOptions()
        {
            RevertOptions();
            ui.Message(T("Не удалось применить настройки","Could not apply settings"));
        }

        void RevertOptions()
        {
            if(preview==null) return;
            preview=null;
            ApplyRuntime(preferences);
            Navigate(Page.Options);
        }

        void ResumeClub()
        {
            ClubState next;
            try { next=ClubRecovery.Resume(slot); }
            catch(Exception) { ui.Message(T("Нет доступного сохранения","No readable save")); return; }
            Begin(next);
        }

        bool AutoSave()
        {
            try { ClubRecovery.Store(slot,state); return true; }
            catch(Exception) { return false; }
        }

        void ShiftSave()
        {
            bool ok=AutoSave();
            noticeUntil=Time.unscaledTime+(ok?2f:6f);
            ui.Message(ok?T("Автосохранение выполнено","Autosaved"):
                T("Не удалось записать автосохранение. Сохраните вручную.","Autosave failed. Save manually."));
        }

        internal bool PrepareExit()
        {
            if(preview!=null) RevertOptions();
            if(!inClub || discardOnExit || AutoSave()) return true;
            Navigate(Page.ExitFailed);
            return false;
        }

        void ExitWarning()
        {
            ui.Screen(T("Не удалось сохранить","Save failed"),
                T("При выходе последние изменения будут потеряны.","Leaving now will lose unsaved progress."));
            ui.Action("cancel",T("Вернуться в паузу","Back to pause"),Pause);
            ui.Action("retry",T("Повторить и выйти","Retry and exit"),()=>Application.Quit());
            ui.Action("discard",T("Выйти без сохранения","Exit without saving"),()=>{
                discardOnExit=true;
                Application.Quit();
            });
        }
    }
}
