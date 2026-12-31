using System.Reflection;
using System.Text;
using TMPro;

namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static readonly FieldInfo Chars=typeof(TMP_Text).GetField("m_char_buffer",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public);
        static string Rendered(TMP_Text t) {
            if(!t)return "";
            int[] chars=Chars==null?null:Chars.GetValue(t) as int[];
            if(chars==null)return t.text??"";
            var b=new StringBuilder();
            foreach(int c in chars) {
                if(c==0)break;
                if(c>0 && c<=65535)b.Append((char)c);
                else if(c>65535 && c<=0x10ffff)b.Append(char.ConvertFromUtf32(c));
            }
            return b.ToString();
        }
    }
}
