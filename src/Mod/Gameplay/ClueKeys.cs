namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        bool CanFindClue(bool captionOnly) {
            return view!=null && view.ClueKeys && overlay=="" && scene=="MainScene" && main.@object &&
                !main.@object.menuOpen && !main.@object.debugMode && (!captionOnly || view.CameraCaptions);
        }
        void FindClue(bool captionOnly) {
            CancelReading();
            var target=view.NextClue(row,captionOnly);
            if(target==null) {
                string reason=L(view.Tuning?"ad.tuning":captionOnly?"noCaptionClue":"noClueHere");
                if(captionOnly)Manual(reason);
                else Focus(view.MissingClue(view.Rows.IndexOf(row)+1,reason),true);
                return;
            }
            // One explicit key press, one link on the current caption.
            // Never take an object or wait for an upcoming line.
            if(captionOnly)Act(target.Do,true);
            else Focus(target,true);
        }
        void Collected(storyController story,string key,string word) {
            if(row!=null && row.ClueKey==(key??""))row.Collected=true;
            justNoted=(story?story.getStoryId():"")+"."+key;
            Announce(L("noted",word));
        }
    }
}
