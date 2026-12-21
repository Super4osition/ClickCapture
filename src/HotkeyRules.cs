using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ClickCapture
{
    /// 단축키 조합 검증. Error = 저장 불가, Warning = 확인 후 저장 가능.
    static class HotkeyRules
    {
        public static readonly Keys[] AllowedKeys = BuildAllowed();

        static Keys[] BuildAllowed()
        {
            List<Keys> keys = new List<Keys>();
            for (Keys k = Keys.A; k <= Keys.Z; k++) keys.Add(k);
            for (Keys k = Keys.D0; k <= Keys.D9; k++) keys.Add(k);
            for (Keys k = Keys.F1; k <= Keys.F12; k++) keys.Add(k);
            keys.AddRange(new Keys[] { Keys.PrintScreen, Keys.Insert, Keys.Pause, Keys.Scroll, Keys.Space });
            return keys.ToArray();
        }

        public static bool IsAllowedKey(Keys k) { return Array.IndexOf(AllowedKeys, k) >= 0; }

        static bool IsTypingKey(Keys k)
        {
            return (k >= Keys.A && k <= Keys.Z) || (k >= Keys.D0 && k <= Keys.D9) || k == Keys.Space;
        }

        /// 저장할 수 없는 조합이면 이유를, 괜찮으면 null.
        public static string Error(bool ctrl, bool alt, bool shift, bool win, Keys key)
        {
            if (!IsAllowedKey(key))
                return "지원하지 않는 키입니다.";
            bool any = ctrl || alt || shift || win;
            if (!any && IsTypingKey(key))
                return "문자·숫자·Space 키는 단독으로 쓸 수 없습니다. 평소 타자 입력이 막힙니다.";
            if (shift && !ctrl && !alt && !win && IsTypingKey(key))
                return "Shift+" + Settings.KeyName(key) + " 는 대문자·기호 입력에 쓰이므로 지정할 수 없습니다.";
            if (win && key == Keys.L && !ctrl && !alt && !shift)
                return "Win+L(화면 잠금)은 Windows가 먼저 처리하므로 가로챌 수 없습니다.";
            if (win && ctrl && key == Keys.D && !alt && !shift)
                return "Win+Ctrl+D(새 가상 데스크톱)는 가로채기가 불안정해 지정할 수 없습니다.";
            if (ctrl && (key == Keys.Pause || key == Keys.Scroll))
                return "Ctrl+" + Settings.KeyName(key) + " 는 Windows가 Break 키로 바꿔 보내므로 인식되지 않습니다.";
            if (alt && !ctrl && !shift && !win && key == Keys.F4)
                return "Alt+F4(창 닫기)는 지정할 수 없습니다.";
            return null;
        }

        /// 다른 기능을 덮어쓰는 조합이면 설명을, 아니면 null.
        public static string Warning(bool ctrl, bool alt, bool shift, bool win, Keys key)
        {
            string combo = Combo(ctrl, alt, shift, win, key);
            string known;
            if (Known.TryGetValue(combo, out known))
                return combo + " 는 원래 '" + known + "' 단축키입니다. ClickCapture 실행 중에는 이 기능을 쓸 수 없게 됩니다.";
            if (ctrl && !alt && !shift && !win && key >= Keys.A && key <= Keys.Z)
                return "Ctrl+" + Settings.KeyName(key) + " 는 많은 프로그램이 쓰는 단축키입니다. 모든 프로그램에서 가로채게 됩니다.";
            if (ctrl && alt && !win && IsTypingKey(key))
                return "Ctrl+Alt+문자는 일부 키보드 배열에서 AltGr 특수문자 입력과 겹칠 수 있습니다.";
            if (!ctrl && !alt && !shift && !win)
                return Settings.KeyName(key) + " 키를 단독으로 쓰면 원래 기능(다른 프로그램의 " + Settings.KeyName(key) + ")이 모두 막힙니다.";
            return null;
        }

        static string Combo(bool ctrl, bool alt, bool shift, bool win, Keys key)
        {
            return new Hotkey(ctrl, alt, shift, win, key).Text();
        }

        static readonly Dictionary<string, string> Known = new Dictionary<string, string>
        {
            { "Win+S", "Windows 검색" },
            { "Shift+Win+S", "Windows 캡처 도구" },
            { "PrintScreen", "Windows 캡처 도구(PrintScreen)" },
            { "Alt+PrintScreen", "활성 창 캡처" },
            { "Win+PrintScreen", "전체 화면 저장" },
            { "Win+B", "작업 표시줄 알림 영역으로 이동" },
            { "Win+D", "바탕 화면 보기" },
            { "Win+E", "파일 탐색기" },
            { "Win+R", "실행" },
            { "Win+I", "설정" },
            { "Win+X", "빠른 링크 메뉴" },
            { "Win+A", "빠른 설정" },
            { "Win+N", "알림 센터" },
            { "Win+V", "클립보드 기록" },
            { "Win+H", "음성 입력" },
            { "Win+K", "캐스트" },
            { "Win+P", "디스플레이 전환" },
            { "Win+M", "모든 창 최소화" },
            { "Win+G", "Xbox Game Bar" },
            { "Win+W", "위젯" },
            { "Win+C", "Copilot" },
            { "Win+Space", "입력 언어 전환" },
            { "Ctrl+Space", "IME 전환(한/영 등)" },
            { "Shift+Space", "한/영 전환(일부 설정)" },
            { "Alt+Space", "창 메뉴" },
            { "Ctrl+B", "굵게(Bold)" },
            { "Ctrl+Insert", "복사" },
            { "Shift+Insert", "붙여넣기" },
            { "Ctrl+Shift+Win+B", "그래픽 드라이버 재시작" },
            { "F1", "도움말" },
            { "F5", "새로 고침" },
            { "F11", "전체 화면" },
        };
    }
}
