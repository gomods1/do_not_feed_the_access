using System;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        bool boardMenu;
        string lastBoard="";
        bool boardPending;
        Minigame2048Controller BoardGame {get{return Part<Minigame2048Controller>("2048Session");}}
        static string[] BoardRows(Minigame2048Controller game) {
            var rows=new string[4];
            for(int y=3;y>=0;y--) {
                int count=0;
                var cells=new string[4];
                for(int x=0;x<4;x++) {
                    var tile=game.grid[x,y];
                    cells[x]=tile?tile.tileValue.ToString():"0";
                    if(tile)count++;
                }
                rows[3-y]=L("boardRow",4-y,count==0?L("empty"):string.Join(", ",cells));
            }
            return rows;
        }
        bool BoardKey(string key) {
            var game=BoardGame;
            if(!game)return false;
            if(key=="tab" || key=="prev" || key=="enter"){
                boardMenu=true;nextScan=0;return true;
            }
            if(key=="r"){Say(boardPending?L("boardBusy"):view.Message);return true;}
            int d=Array.IndexOf(new[]{"up","down","left","right"},key);
            if(d<0)return false;
            if(boardPending || !Minigame2048Controller.done || game.paused || !Controls.Field<bool>(game,"go")) {
                Say(L("boardBusy"));return true;
            }
            lastBoard=Join(BoardRows(game));
            boardPending=true;
            game.Move(d);
            return true;
        }
        void CloseBoard(AppController app,Minigame2048Controller game) {
            Ask(L("boardClose"),delegate{
                boardMenu=boardPending=false;
                Click(game.CloseButton);
                main.winManager.closeApp(app.type);
            });
        }
        View Board(AppController app) {
            var game=BoardGame;
            if(!game)return new View("tiles.wait",L("loading"));
            string title=Label(app.gameObject,"appName");
            bool finished=On(game.MenuObject);
            string[] rows=BoardRows(game);
            string body=Join(rows);
            string score=L("boardScore",TextOf(game.ScoreCurrentText.gameObject),TextOf(game.ScoreHighText.gameObject));
            if(finished) {
                var over=new View("tiles.over",title);
                over.Message=Join(Label(game.WinText.gameObject),Label(game.LoseText.gameObject),score);
                over.Back=delegate{CloseBoard(app,game);};
                if(Controls.Enabled(game.ResumeButton))Button(over,game.ResumeButton,"resume",L("resume"));
                Button(over,game.RestartButton,"restart",L("boardAgain"));
                over.Add("close",L("close"),over.Back);
                over.Note(body);
                boardPending=boardMenu=false;
                return over;
            }
            if(boardPending && (!Minigame2048Controller.done || Controls.Field<bool>(game,"spawnWaiting") || !Controls.Field<bool>(game,"go")) &&
               view!=null && view.Id=="tiles")return view;
            if(boardPending && body==lastBoard)Say(L("boardSame"));
            boardPending=false;
            if(boardMenu) {
                var menu=new View("tiles.menu",Join(title,score));
                menu.Help="helpBoard";
                menu.Back=delegate{boardMenu=false;};
                menu.Preferred="play";
                menu.Group=title;
                menu.Add("play",L("boardPlay"),menu.Back);
                for(int i=0;i<4;i++)menu.Read("row"+i,rows[i]);
                menu.Add("minimize",L("boardHide"),delegate{
                    boardMenu=false;Click(Part<minimizeButton>(Child(app.gameObject,"2048Bar/minimize")));
                });
                menu.Add("close",L("close"),delegate{CloseBoard(app,game);});
                menu.Note(body);
                return menu;
            }
            var v=new View("tiles",Join(title,L("boardHint")));
            v.Help="helpBoard";
            v.Description=L("ad.board");
            v.Message=Join(body,score);
            v.Back=delegate{boardMenu=true;};
            return v;
        }
        static string Label(GameObject obj){return TextOf(obj);}
    }
}
