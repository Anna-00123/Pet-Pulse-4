#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace WireframeGen
{
    public static class Program
    {
        const string FONT = "Segoe UI, Inter, Arial, sans-serif";
        const string BG = "#FFFFFF", PANEL = "#F5F5F5", CARD = "#FAFAFA", LINE = "#BDBDBD", LINE_DARK = "#757575";
        const string TEXT = "#212121", MUTED = "#8A8A8A", DARK = "#424242", ERR = "#C62828", BAR = "#D6D6D6";

        const int U = 8;
        const int D_W = 1440, D_H = 896;
        const int SIDEBAR = 240, MARGIN = 32;
        const int X0 = SIDEBAR + MARGIN;
        const int CONTENT_W = D_W - X0 - MARGIN;
        const int COLS = 12, COL_W = 80, GUT = 16;

        const int M_W = 390, M_H = 844;
        const int M_MARGIN = 16, M_GUT = 16, M_COLS = 4;
        const int M_CONTENT = M_W - 2 * M_MARGIN;
        const double M_COL = (M_CONTENT - (M_COLS - 1) * M_GUT) / (double)M_COLS;

        static double ColX(int i) => X0 + (i - 1) * (COL_W + GUT);
        static double Span(int n) => n * COL_W + (n - 1) * GUT;
        static double MColX(int i) => M_MARGIN + (i - 1) * (M_COL + M_GUT);
        static double MSpan(int n) => n * M_COL + (n - 1) * M_GUT;

        static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static string Esc(string s) => SecurityElement.Escape(s);

        public class Hot
        {
            public double x { get; set; }
            public double y { get; set; }
            public double w { get; set; }
            public double h { get; set; }
            public string to { get; set; }
        }

        public class Canvas
        {
            public string Name, Title, Device;
            public int W, H;
            public List<string> Els = new List<string>();
            public List<string> Overlay = new List<string>();
            public List<Hot> Hotspots = new List<Hot>();
            public List<(string what, double x, double y, double w, double h)> Checked = new List<(string, double, double, double, double)>();

            public Canvas(string name, int w, int h, string title, string device = "desktop")
            {
                Name = name; W = w; H = h; Title = title; Device = device;
            }

            void Add(string s, bool overlay) { if (overlay) Overlay.Add(s); else Els.Add(s); }

            public void Rect(double x, double y, double w, double h, string fill = BG, string stroke = LINE, double sw = 1, double r = 0,
                string dash = null, double? opacity = null, bool overlay = false, string check = null)
            {
                string d = dash != null ? $" stroke-dasharray=\"{dash}\"" : "";
                string o = opacity.HasValue ? $" fill-opacity=\"{F(opacity.Value)}\"" : "";
                string st = stroke != null ? $"stroke=\"{stroke}\" stroke-width=\"{F(sw)}\"" : "stroke=\"none\"";
                Add($"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(w)}\" height=\"{F(h)}\" rx=\"{F(r)}\" fill=\"{fill}\"{o} {st}{d}/>", overlay);
                if (check != null) Checked.Add((check, x, y, w, h));
            }

            public void Line(double x1, double y1, double x2, double y2, string stroke = LINE, double sw = 1, string dash = null, bool overlay = false, double? op = null)
            {
                string d = dash != null ? $" stroke-dasharray=\"{dash}\"" : "";
                string o = op.HasValue ? $" stroke-opacity=\"{F(op.Value)}\"" : "";
                Add($"<line x1=\"{F(x1)}\" y1=\"{F(y1)}\" x2=\"{F(x2)}\" y2=\"{F(y2)}\" stroke=\"{stroke}\" stroke-width=\"{F(sw)}\"{d}{o}/>", overlay);
            }

            public void Text(double x, double y, string s, double size = 14, int weight = 400, string fill = TEXT, string anchor = "start", bool overlay = false)
            {
                Add($"<text x=\"{F(x)}\" y=\"{F(y)}\" font-family=\"{FONT}\" font-size=\"{F(size)}\" font-weight=\"{weight}\" fill=\"{fill}\" text-anchor=\"{anchor}\">{Esc(s)}</text>", overlay);
            }

            public void Circle(double cx, double cy, double r, string fill = BG, string stroke = LINE, double sw = 1, bool overlay = false)
            {
                Add($"<circle cx=\"{F(cx)}\" cy=\"{F(cy)}\" r=\"{F(r)}\" fill=\"{fill}\" stroke=\"{stroke}\" stroke-width=\"{F(sw)}\"/>", overlay);
            }

            public void Path(string d, string extra, bool overlay = false) => Add($"<path d=\"{d}\" {extra}/>", overlay);

            public void HotSpot(double x, double y, double w, double h, string to) => Hotspots.Add(new Hot { x = x, y = y, w = w, h = h, to = to });

            public void Img(double x, double y, double w, double h)
            {
                Rect(x, y, w, h, "#EEEEEE", LINE);
                Line(x, y, x + w, y + h);
                Line(x + w, y, x, y + h);
            }

            public void Bars(double x, double y, double[] widths, double h = 8, double gap = 8)
            {
                for (int i = 0; i < widths.Length; i++)
                    Rect(x, y + i * (h + gap), widths[i], h, BAR, null, r: 4);
            }

            public void Card(double x, double y, double w, double h, string label = null) => Rect(x, y, w, h, CARD, LINE, r: 8, check: label);

            public void Button(double x, double y, double w, double h, string label, string kind = "primary", string to = null, double size = 14)
            {
                string col;
                switch (kind)
                {
                    case "primary": Rect(x, y, w, h, DARK, DARK, r: 6, check: "кнопка " + label); col = "#FFFFFF"; break;
                    case "danger": Rect(x, y, w, h, BG, ERR, 1.5, 6, check: "кнопка " + label); col = ERR; break;
                    case "disabled": Rect(x, y, w, h, "#EEEEEE", LINE, r: 6, dash: "4 4", check: "кнопка " + label); col = "#9E9E9E"; break;
                    case "ghost": Rect(x, y, w, h, BG, null, r: 6, check: "кнопка " + label); col = TEXT; break;
                    default: Rect(x, y, w, h, BG, LINE_DARK, 1.5, 6, check: "кнопка " + label); col = TEXT; break;
                }
                Text(x + w / 2, y + h / 2 + size * 0.36, label, size, 600, col, "middle");
                if (to != null) HotSpot(x, y, w, h, to);
            }

            public void Field(double x, double y, double w, double h, string value = "", string label = null, bool ph = true, string error = null, bool check = true)
            {
                if (label != null) Text(x, y - 8, label, 13, 600, TEXT);
                string stroke = error != null ? ERR : LINE_DARK;
                double sw = error != null ? 2 : 1;
                Rect(x, y, w, h, BG, stroke, sw, 4, check: check ? "поле " + (label ?? value) : null);
                if (!string.IsNullOrEmpty(value)) Text(x + 12, y + h / 2 + 5, value, 14, 400, ph ? MUTED : TEXT);
                if (error != null) Text(x, y + h + 20, "⚠ " + error, 13, 600, ERR);
            }

            public void Select(double x, double y, double w, double h, string value, string label = null)
            {
                Field(x, y, w, h, value, label, false);
                double cx = x + w - 20;
                Path($"M{F(cx - 5)},{F(y + h / 2 - 3)} L{F(cx)},{F(y + h / 2 + 3)} L{F(cx + 5)},{F(y + h / 2 - 3)}", $"fill=\"none\" stroke=\"{LINE_DARK}\" stroke-width=\"1.5\"");
            }

            public void Chip(double x, double y, double w, double h, string label, bool active = false, double size = 13)
            {
                Rect(x, y, w, h, active ? DARK : BG, active ? DARK : LINE_DARK, r: h / 2, check: "чип " + label);
                Text(x + w / 2, y + h / 2 + 4.5, label, size, 600, active ? "#FFFFFF" : TEXT, "middle");
            }

            public void Icon(double x, double y, double s = 16, string kind = "sq")
            {
                if (kind == "circle") Circle(x + s / 2, y + s / 2, s / 2, "#E0E0E0", LINE_DARK);
                else Rect(x, y, s, s, "#E0E0E0", LINE_DARK, r: 3);
            }

            public void Burger(double x, double y, string to = null)
            {
                Rect(x, y, 40, 40, BG, LINE_DARK, r: 6, check: "кнопка ≡");
                for (int i = 0; i < 3; i++) Rect(x + 10, y + 12 + i * 7, 20, 2, DARK, null);
                if (to != null) HotSpot(x, y, 40, 40, to);
            }

            public void Checkbox(double x, double y, bool on = false)
            {
                Rect(x, y, 16, 16, on ? DARK : BG, LINE_DARK, r: 3);
                if (on) Path($"M{F(x + 3)},{F(y + 8)} L{F(x + 7)},{F(y + 12)} L{F(x + 13)},{F(y + 4)}", "fill=\"none\" stroke=\"#fff\" stroke-width=\"2\"");
            }

            public void Radio(double x, double y, double w, double h, string label, bool on = false)
            {
                Rect(x, y, w, h, BG, on ? DARK : LINE_DARK, on ? 2 : 1, 6, check: "радіо " + label);
                Circle(x + 20, y + h / 2, 8, BG, LINE_DARK);
                if (on) Circle(x + 20, y + h / 2, 4, DARK, DARK);
                Text(x + 40, y + h / 2 + 5, label, 14, 600, TEXT);
            }

            public void Grid12()
            {
                for (int i = 1; i <= COLS; i++) Rect(ColX(i), 0, COL_W, H, "#E53935", null, opacity: 0.07, overlay: true);
                Line(X0, 0, X0, H, "#E53935", 1, "6 4", true, 0.6);
                Line(X0 + CONTENT_W, 0, X0 + CONTENT_W, H, "#E53935", 1, "6 4", true, 0.6);
            }

            public void GridMobile()
            {
                for (int i = 1; i <= M_COLS; i++) Rect(Math.Round(MColX(i), 1), 0, M_COL, H, "#E53935", null, opacity: 0.07, overlay: true);
            }

            public void Baseline()
            {
                for (int y = 0; y <= H; y += U) Line(0, y, W, y, "#1E88E5", 1, null, true, y % 64 == 0 ? 0.22 : 0.09);
            }

            public void Dim(double x1, double y1, double x2, double y2, string label, string color = "#D81B60")
            {
                Line(x1, y1, x2, y2, color, 1.5, null, true);
                double cx, cy;
                if (y1 == y2)
                {
                    Line(x1, y1 - 6, x1, y1 + 6, color, 1.5, null, true);
                    Line(x2, y2 - 6, x2, y2 + 6, color, 1.5, null, true);
                    cx = (x1 + x2) / 2; cy = y1;
                }
                else
                {
                    Line(x1 - 6, y1, x1 + 6, y1, color, 1.5, null, true);
                    Line(x2 - 6, y2, x2 + 6, y2, color, 1.5, null, true);
                    cx = x1; cy = (y1 + y2) / 2;
                }
                double tw = 8 * label.Length + 12;
                Rect(cx - tw / 2, cy - 11, tw, 22, color, null, r: 4, overlay: true);
                Text(cx, cy + 5, label, 12, 700, "#FFFFFF", "middle", true);
            }

            public void Tag(double x, double y, double w, double h, string label, string color = "#6A1B9A", bool right = false)
            {
                Rect(x, y, w, h, color, color, 2, 8, "8 4", 0.05, true);
                double tw = 7.2 * label.Length + 16;
                double lx = right ? x + w + 8 : x;
                double ly = right ? y + h / 2 - 11 : y - 24;
                Rect(lx, ly, tw, 22, color, null, r: 4, overlay: true);
                Text(lx + 8, ly + 16, label, 12, 700, "#FFFFFF", "start", true);
            }

            public void ZPath((double x, double y)[] pts, string[] labels, string color = "#EF6C00")
            {
                string d = string.Join(" ", pts.Select((p, i) => (i == 0 ? "M" : "L") + F(p.x) + "," + F(p.y)));
                Path(d, $"fill=\"none\" stroke=\"{color}\" stroke-width=\"5\" stroke-opacity=\"0.75\" stroke-linejoin=\"round\"", true);
                for (int i = 0; i < pts.Length; i++)
                {
                    Circle(pts[i].x, pts[i].y, 18, color, "#FFFFFF", 3, true);
                    Text(pts[i].x, pts[i].y + 6, (i + 1).ToString(), 16, 800, "#FFFFFF", "middle", true);
                    Callout(pts[i].x, pts[i].y, labels[i], color);
                }
            }

            public void Callout(double x, double y, string lab, string color)
            {
                double tw = 7.4 * lab.Length + 20;
                double lx = Math.Min(Math.Max(x - tw / 2, 8), W - tw - 8);
                double ly = y < H / 2.0 ? y + 26 : y - 56;
                Rect(lx, ly, tw, 28, "#FFFFFF", color, 2, 6, overlay: true);
                Text(lx + 10, ly + 19, lab, 13, 700, color, "start", true);
            }

            public void FBands((double x, double y, double w, double h, string lab)[] bands, double kx, double ky, string color = "#00897B")
            {
                for (int i = 0; i < bands.Length; i++)
                {
                    var b = bands[i];
                    Rect(b.x, b.y, b.w, b.h, color, color, 2, 8, opacity: 0.16, overlay: true);
                    Circle(b.x + 4, b.y + 4, 18, color, "#FFFFFF", 3, true);
                    Text(b.x + 4, b.y + 10, (i + 1).ToString(), 16, 800, "#FFFFFF", "middle", true);
                }
                double kw = bands.Max(b => 7.4 * b.lab.Length) + 56;
                Rect(kx, ky, kw, 24 + 32 * bands.Length, "#FFFFFF", color, 2, 8, overlay: true);
                for (int i = 0; i < bands.Length; i++)
                {
                    double yy = ky + 28 + i * 32;
                    Circle(kx + 24, yy - 5, 12, color, "#FFFFFF", 2, true);
                    Text(kx + 24, yy, (i + 1).ToString(), 13, 800, "#FFFFFF", "middle", true);
                    Text(kx + 44, yy, bands[i].lab, 13, 700, color, "start", true);
                }
            }

            public void Legend(string s)
            {
                double tw = 7.2 * s.Length + 24;
                double ly = Device == "mobile" ? H - 120 : H - 36;
                Rect(W - tw - 8, ly, tw, 28, "#263238", null, r: 6, overlay: true);
                Text(W - tw + 4, ly + 19, s, 12, 600, "#FFFFFF", "start", true);
            }

            public string Svg(bool withOverlay = true)
            {
                var body = string.Join("\n", withOverlay ? Els.Concat(Overlay) : Els);
                return $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{W}\" height=\"{H}\" viewBox=\"0 0 {W} {H}\">\n<title>{Esc(Title)}</title>\n<rect width=\"{W}\" height=\"{H}\" fill=\"{BG}\"/>\n{body}\n</svg>\n";
            }
        }

        static readonly (string lab, string to)[] NAV = { ("Запис ліків", "D1"), ("Документи", null), ("Нагадування", null), ("Здоров'я та пульс", null) };

        static readonly (string n, string dose, string day, bool today)[] MEDS =
        {
            ("Вітаміни Canina V20", "1 таблетка", "Сьогодні", true),
            ("Краплі «Барс» від бліх", "4 краплі", "Сьогодні", true),
            ("Пробіотик ProColin", "2 мл", "Завтра", false),
            ("Мазь «Левомеколь»", "тонкий шар", "Сьогодні", false),
            ("Глюкозамін 500", "½ таблетки", "Завтра", false)
        };

        static readonly (string n, string a, string r, string meta)[] CLINICS =
        {
            ("ВетКлініка «Добрий лікар»", "вул. Сумська, 24", "4,9", "0,4 км · 212 відгуків"),
            ("Зооцентр «Лапа до лапи»", "просп. Науки, 18", "4,8", "0,7 км · 187 відгуків"),
            ("Клініка «АйБоліт»", "вул. Пушкінська, 40", "4,7", "1,1 км · 143 відгуки"),
            ("ВетЦентр «Пухнастик»", "вул. Клочківська, 9", "4,6", "1,4 км · 96 відгуків"),
            ("Зоолікарня «24/7»", "просп. Незалежності, 33", "4,9", "1,8 км · 301 відгук"),
            ("Ветклініка «Хвостик»", "вул. Данилевського, 7", "4,5", "2,2 км · 74 відгуки"),
            ("Клініка «ВетМайстер»", "вул. Гуданова, 15", "4,7", "2,6 км · 128 відгуків")
        };

        static readonly string[] TIMES = Enumerable.Range(9, 12).SelectMany(h => new[] { $"{h:00}:00", $"{h:00}:30" }).ToArray();
        static readonly HashSet<string> BUSY = new HashSet<string> { "10:00", "12:30", "15:00", "17:30", "19:00" };

        static void Sidebar(Canvas c, int active = 0)
        {
            c.Rect(0, 0, SIDEBAR, D_H, PANEL, LINE, check: "бічна панель 240");
            c.Circle(44, 44, 20, "#E0E0E0", LINE_DARK);
            c.Text(72, 50, "Pet_Pulse_4", 20, 800);
            for (int i = 0; i < NAV.Length; i++)
            {
                int y = 96 + i * 48;
                bool on = i == active;
                c.Rect(24, y, 192, 40, on ? DARK : BG, on ? DARK : LINE, r: 6, check: "пункт меню " + NAV[i].lab);
                c.Icon(40, y + 12, 16);
                c.Text(64, y + 25, NAV[i].lab, 14, 600, on ? "#FFFFFF" : TEXT);
                if (NAV[i].to != null) c.HotSpot(24, y, 192, 40, NAV[i].to);
            }
            c.Line(24, D_H - 152, 216, D_H - 152);
            c.Button(24, D_H - 136, 192, 40, "Про застосунок", "secondary");
            c.Button(24, D_H - 88, 192, 40, "Вихід", "danger");
            c.Text(120, D_H - 24, "v1.4.0-wf · ХАІ 2026", 11, 400, MUTED, "middle");
        }

        static void Header(Canvas c, string title, string menuTo = "D1m")
        {
            c.Text(X0, 62, title, 28, 800);
            c.Burger(X0 + CONTENT_W - 40, 32, menuTo);
        }

        static void Stepper(Canvas c, int step, double x = X0, double w = CONTENT_W, double y = 88, bool mobile = false)
        {
            string[] full = { "1 · Клініка", "2 · Дата і час", "3 · Дані тварини" };
            string[] shortL = { "Клініка", "Дата і час", "Дані тварини" };
            double gap = mobile ? M_GUT : GUT;
            double sw = (w - 2 * gap) / 3;
            for (int i = 0; i < 3; i++)
            {
                double sx = x + i * (sw + gap);
                bool done = i + 1 <= step;
                c.Rect(sx, y, sw, 8, done ? DARK : "#E0E0E0", null, r: 4);
                c.Text(sx, y + 28, mobile ? shortL[i] : full[i], mobile ? 12 : 13, i + 1 == step ? 700 : 400, done ? TEXT : MUTED);
            }
        }

        static Canvas D1(bool menu = false)
        {
            var c = new Canvas(menu ? "D1m" : "D1", D_W, D_H, "D1 · Головний екран «Запис ліків» (1440)");
            Sidebar(c, 0);
            Header(c, "Графік та запис ліків", menu ? "D1" : "D1m");
            var stats = new[] { ("Ліки на сьогодні", "3 прийоми"), ("Активні нагадування", "2 з 3"), ("Наступний візит", "03.12 · 11:00") };
            for (int i = 0; i < 3; i++)
            {
                double x = ColX(1 + i * 4);
                c.Card(x, 96, Span(4), 96, "картка статусу");
                c.Icon(x + 16, 112, 24, "circle");
                c.Text(x + 56, 130, stats[i].Item1, 13, 600, MUTED);
                c.Text(x + 16, 172, stats[i].Item2, 24, 800);
            }
            c.Card(X0, 216, CONTENT_W, 72, "картка форми додавання");
            c.Field(X0 + 16, 232, ColX(7) - GUT - (X0 + 16), 40, "Назва препарату");
            c.Field(ColX(7), 232, Span(2), 40, "Доза");
            c.Select(ColX(9), 232, Span(2), 40, "Сьогодні");
            c.Button(ColX(11), 232, Span(2) - 16, 40, "+ Додати");
            c.Text(X0, 336, "Список ліків · 5 записів", 16, 700);
            c.Text(X0 + CONTENT_W, 336, "Сортування: за днем ▾", 13, 600, MUTED, "end");
            for (int i = 0; i < MEDS.Length; i++)
            {
                var m = MEDS[i];
                int y = 352 + i * 72;
                c.Rect(X0, y, CONTENT_W, 64, BG, LINE, r: 8, check: "рядок ліків");
                c.Checkbox(X0 + 16, y + 24, i == 1);
                c.Text(X0 + 48, y + 28, m.n, 15, 700);
                c.Bars(X0 + 48, y + 40, new double[] { 160 }, 8);
                c.Text(ColX(7), y + 37, m.dose, 14, 400, MUTED);
                c.Text(ColX(9), y + 37, m.day, 13, 600, MUTED);
                if (m.today) c.Chip(ColX(11), y + 20, 96, 24, "Сьогодні", true, 12);
            }
            c.Text(X0, D_H - 46, "Обрано: 1", 13, 600, MUTED);
            c.Button(X0 + CONTENT_W - Span(2), D_H - 72, Span(2), 40, "Видалити обране", "danger");
            if (menu)
            {
                double mx = X0 + CONTENT_W - 264, my = 80;
                c.Rect(mx + 4, my + 6, 264, 168, "#000000", null, r: 10, opacity: 0.12);
                c.Rect(mx, my, 264, 168, BG, LINE_DARK, r: 10, check: "спливаюче меню ≡");
                var items = new[] { ("Налаштування", (string)null), ("Записатися до ветеринара", "D2"), ("Світла тема", null) };
                for (int i = 0; i < items.Length; i++)
                {
                    double y = my + 8 + i * 48 + (i == 2 ? 16 : 0);
                    c.Rect(mx + 8, y, 248, 40, items[i].Item2 != null ? "#EEEEEE" : BG, null, r: 6);
                    c.Icon(mx + 24, y + 12, 16);
                    c.Text(mx + 48, y + 25, items[i].Item1, 14, 600);
                    if (items[i].Item2 != null) c.HotSpot(mx + 8, y, 248, 40, items[i].Item2);
                }
                c.Line(mx + 16, my + 112, mx + 248, my + 112);
            }
            return c;
        }

        static Canvas D2()
        {
            var c = new Canvas("D2", D_W, D_H, "D2 · Каталог клінік — Крок 1 з 3 (1440)");
            Sidebar(c, -1);
            Header(c, "Запис до ветеринара");
            Stepper(c, 1);
            c.Field(X0, 144, Span(6), 40, "🔍  Пошук клініки або вулиці");
            string[] chips = { "Найближчі", "Рейтинг", "Відгуки" };
            for (int i = 0; i < 3; i++) c.Chip(ColX(7) + i * 120, 144, 112, 40, chips[i], i == 0);
            c.Text(X0 + CONTENT_W, 170, "10 клінік", 13, 600, MUTED, "end");
            for (int i = 0; i < CLINICS.Length; i++)
            {
                var k = CLINICS[i];
                int y = 208 + i * 80;
                c.Rect(X0, y, CONTENT_W, 72, BG, LINE, r: 8, check: "рядок клініки");
                c.Img(X0 + 16, y + 16, 40, 40);
                c.Text(X0 + 72, y + 32, k.n, 16, 700);
                c.Text(X0 + 72, y + 54, k.a, 13, 400, MUTED);
                c.Text(ColX(11) + 40, y + 32, "★ " + k.r, 16, 800, TEXT, "end");
                c.Text(ColX(11) + 40, y + 54, k.meta, 12, 400, MUTED, "end");
                c.Text(X0 + CONTENT_W - 24, y + 42, "›", 24, 400, LINE_DARK, "middle");
                if (i == 0) c.HotSpot(X0, y, CONTENT_W, 72, "D3");
            }
            c.Button(X0, D_H - 72, 128, 40, "← Назад", "secondary", "D1");
            c.Text(X0 + 152, D_H - 47, "Оберіть клініку — відкриється її картка з вільним часом", 13, 400, MUTED);
            return c;
        }

        static Canvas D3(string state = "empty")
        {
            string name = state == "error" ? "D3e" : state == "selected" ? "D3s" : "D3";
            var c = new Canvas(name, D_W, D_H, "D3 · Детальна картка клініки — Крок 2 з 3 (1440)");
            Sidebar(c, -1);
            Header(c, "Запис до ветеринара");
            Stepper(c, 2);
            double L = Span(8);
            c.Card(X0, 144, L, 136, "картка клініки");
            c.Img(X0 + 16, 160, 104, 104);
            c.Text(X0 + 144, 184, "ВетКлініка «Добрий лікар»", 20, 800);
            c.Text(X0 + 144, 208, "вул. Сумська, 24 · Пн–Сб 08:00–20:00", 13, 400, MUTED);
            string[] chips = { "★ 4,9", "0,4 км", "212 відгуків" };
            for (int i = 0; i < 3; i++) c.Chip(X0 + 144 + i * 120, 232, 112, 32, chips[i], false, 12);
            c.Select(X0, 328, Span(3), 40, "середа, 03.12", "Дата прийому");
            c.Text(X0, 408, "Час прийому", 13, 600);
            for (int i = 0; i < TIMES.Length; i++)
            {
                string t = TIMES[i];
                int row = i / 8, k = i % 8;
                double x = ColX(1 + k), y = 424 + row * 56;
                bool busy = BUSY.Contains(t);
                bool sel = state == "selected" && t == "11:00";
                bool clicked = state == "error" && t == "10:00";
                if (busy)
                {
                    c.Rect(x, y, 80, 40, "#EEEEEE", clicked ? ERR : LINE, clicked ? 2 : 1, 6, clicked ? null : "3 3", check: "слот " + t);
                    c.Line(x + 8, y + 32, x + 72, y + 8, "#BDBDBD");
                    c.Text(x + 40, y + 25, t, 14, 600, "#9E9E9E", "middle");
                    c.HotSpot(x, y, 80, 40, "D3e");
                }
                else
                {
                    c.Rect(x, y, 80, 40, sel ? DARK : BG, sel ? DARK : LINE_DARK, r: 6, check: "слот " + t);
                    c.Text(x + 40, y + 25, t, 14, 600, sel ? "#FFFFFF" : TEXT, "middle");
                    c.HotSpot(x, y, 80, 40, "D3s");
                }
            }
            int yb = 424 + 3 * 56;
            if (state == "error") c.Text(X0, yb + 16, "⛔ 10:00 — вже заброньовано. Оберіть інший час.", 14, 700, ERR);
            else if (state == "selected") c.Text(X0, yb + 16, "✔ Обрано: середа, 03.12 о 11:00", 14, 700, TEXT);
            else c.Text(X0, yb + 16, "Оберіть вільний час — кнопка «Далі» стане активною", 14, 400, MUTED);
            double lx = X0;
            foreach (var (lab, kind) in new[] { ("вільно", "free"), ("обрано", "sel"), ("зайнято", "busy") })
            {
                c.Rect(lx, yb + 40, 16, 16, kind == "sel" ? DARK : kind == "busy" ? "#EEEEEE" : BG, LINE_DARK, r: 3, dash: kind == "busy" ? "3 3" : null);
                c.Text(lx + 24, yb + 53, lab, 12, 400, MUTED);
                lx += 104;
            }
            double R = ColX(9);
            c.Card(R, 144, Span(4), 264, "картка «Ваш запис»");
            c.Text(R + 16, 176, "Ваш запис", 16, 800);
            var rows = new[] { ("Клініка", "Добрий лікар"), ("Дата", "ср, 03.12"), ("Час", state == "selected" ? "11:00" : "—") };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = 208 + i * 40;
                c.Text(R + 16, y + 16, rows[i].Item1, 13, 400, MUTED);
                c.Text(R + Span(4) - 16, y + 16, rows[i].Item2, 14, 700, TEXT, "end");
                c.Line(R + 16, y + 32, R + Span(4) - 16, y + 32, "#E0E0E0");
            }
            c.Bars(R + 16, 336, new double[] { 280, 200 }, 8);
            c.Text(R + 16, 384, "Нагадування створиться автоматично", 12, 400, MUTED);
            c.Button(X0, D_H - 72, 128, 40, "← Назад", "secondary", "D2");
            if (state == "selected") c.Button(X0 + CONTENT_W - 176, D_H - 72, 176, 40, "Далі →", "primary", "D4");
            else c.Button(X0 + CONTENT_W - 176, D_H - 72, 176, 40, "Далі →", "disabled");
            return c;
        }

        static Canvas D4(bool error = false)
        {
            var c = new Canvas(error ? "D4e" : "D4", D_W, D_H, "D4 · Форма введення «Дані тварини» — Крок 3 з 3 (1440)");
            Sidebar(c, -1);
            Header(c, "Запис до ветеринара");
            Stepper(c, 3);
            c.Card(X0, 144, CONTENT_W, 56, "смуга підсумку");
            c.Icon(X0 + 16, 160, 24, "circle");
            c.Text(X0 + 56, 178, "ВетКлініка «Добрий лікар»  ·  середа, 03.12  ·  11:00", 15, 700);
            c.Button(X0 + CONTENT_W - 128, 152, 112, 40, "Змінити", "ghost", "D3s");
            double W6 = Span(6);
            c.Field(X0, 248, W6, 40, "Бублик", "Кличка тварини *", false);
            c.Text(X0, 328, "Вид *", 13, 600);
            c.Radio(X0, 336, Span(3), 40, "Кіт", false);
            c.Radio(ColX(4), 336, Span(3), 40, "Собака", true);
            c.Field(X0, 424, W6, 40, "Марина К.", "Власник *", false);
            c.Field(X0, 512, W6, 40, error ? "+380 67 12" : "+380 67 123 45 67", "Телефон *", false, error ? "Номер має містити 10–13 цифр" : null);
            double R = ColX(7);
            c.Text(R, 240, "Скарга / причина візиту (необов'язково)", 13, 600);
            c.Rect(R, 248, W6, 304, BG, LINE_DARK, r: 4, check: "поле скарги");
            c.Bars(R + 12, 264, new double[] { 360, 420, 240 }, 8);
            c.Text(R + W6 - 12, 540, "64 / 300", 12, 400, MUTED, "end");
            c.Text(X0, D_H - 47, "* — обов'язкові поля", 13, 400, MUTED);
            c.Button(X0 + CONTENT_W - 176 - 16 - 144, D_H - 72, 144, 40, "Скасувати", "secondary", "D1");
            c.Button(X0 + CONTENT_W - 176, D_H - 72, 176, 40, "Записатися", "primary", error ? "D5" : "D4e");
            return c;
        }

        static Canvas D5()
        {
            var c = new Canvas("D5", D_W, D_H, "D5 · Підтвердження запису (1440)");
            Sidebar(c, 0);
            Header(c, "Запис до ветеринара");
            Stepper(c, 3);
            double x = ColX(3), w = Span(8);
            c.Card(x, 176, w, 432, "картка підтвердження");
            c.Circle(x + w / 2, 240, 32, "#E0E0E0", LINE_DARK);
            c.Text(x + w / 2, 250, "✔", 28, 800, DARK, "middle");
            c.Text(x + w / 2, 320, "Запис підтверджено", 24, 800, TEXT, "middle");
            var rows = new[] { ("Клініка", "ВетКлініка «Добрий лікар», вул. Сумська, 24"), ("Дата і час", "середа, 03.12 · 11:00"),
                               ("Тварина", "Бублик (собака)"), ("Власник", "Марина К., +380 67 123 45 67") };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = 360 + i * 40;
                c.Text(x + 32, y + 24, rows[i].Item1, 13, 400, MUTED);
                c.Text(x + 176, y + 24, rows[i].Item2, 14, 700);
            }
            c.Text(x + w / 2, 552, "Нагадування про візит додано в розділ «Нагадування»", 13, 400, MUTED, "middle");
            c.Button(x + w / 2 - 120, 640, 240, 40, "До головного екрана", "primary", "D1");
            return c;
        }

        static void MAppBar(Canvas c, string title, string back = null, bool menu = true)
        {
            c.Rect(0, 0, M_W, 56, PANEL, LINE, check: "app bar 56");
            if (back != null)
            {
                c.Button(8, 8, 40, 40, "←", "ghost", back, 20);
                c.Text(56, 35, title, 17, 800);
            }
            else
            {
                c.Circle(28, 28, 12, "#E0E0E0", LINE_DARK);
                c.Text(48, 35, title, 17, 800);
            }
            if (menu) c.Burger(M_W - 56, 8, back == null ? "M1m" : null);
        }

        static void MBottomNav(Canvas c, int active = 0)
        {
            c.Rect(0, M_H - 64, M_W, 64, PANEL, LINE, check: "нижня навігація 64");
            string[] labs = { "Ліки", "Документи", "Нагадув.", "Здоров'я" };
            double w = M_W / 4.0;
            for (int i = 0; i < 4; i++)
            {
                double cx = i * w + w / 2;
                bool on = i == active;
                if (on) c.Rect(cx - 32, M_H - 56, 64, 32, "#E0E0E0", null, r: 16);
                c.Icon(cx - 8, M_H - 48, 16);
                c.Text(cx, M_H - 12, labs[i], 11, on ? 700 : 400, on ? TEXT : MUTED, "middle");
            }
        }

        static Canvas M1(bool menu = false)
        {
            var c = new Canvas(menu ? "M1m" : "M1", M_W, M_H, "M1 · Головний екран (390)", "mobile");
            MAppBar(c, "Pet_Pulse_4");
            c.Text(16, 96, "Графік та запис ліків", 22, 800);
            c.Card(16, 120, M_CONTENT, 88, "смуга статусу");
            var st = new[] { ("Сьогодні", "3"), ("Нагадув.", "2/3"), ("Візит", "03.12") };
            for (int i = 0; i < 3; i++)
            {
                double x = 16 + i * (M_CONTENT / 3.0);
                c.Text(x + 16, 152, st[i].Item1, 12, 600, MUTED);
                c.Text(x + 16, 184, st[i].Item2, 20, 800);
                if (i > 0) c.Line(x, 136, x, 192, "#E0E0E0");
            }
            c.Field(16, 224, M_CONTENT, 48, "Назва препарату");
            c.Field(16, 280, MSpan(2), 48, "Доза");
            c.Select(MColX(3), 280, MSpan(2), 48, "Сьогодні");
            c.Button(16, 336, M_CONTENT, 48, "+ Додати");
            c.Text(16, 424, "Список ліків · 5", 15, 700);
            for (int i = 0; i < 4; i++)
            {
                var m = MEDS[i];
                int y = 440 + i * 80;
                c.Rect(16, y, M_CONTENT, 72, BG, LINE, r: 8, check: "рядок ліків (моб.)");
                c.Checkbox(32, y + 28, i == 1);
                c.Text(64, y + 30, m.n, 15, 700);
                c.Text(64, y + 52, $"{m.dose} · {m.day}", 13, 400, MUTED);
                if (m.today) c.Chip(M_W - 120, y + 24, 88, 24, "Сьогодні", true, 11);
            }
            MBottomNav(c, 0);
            if (menu)
            {
                c.Rect(0, 0, M_W, M_H, "#000000", null, opacity: 0.35);
                c.Rect(0, M_H - 264, M_W, 264, BG, LINE_DARK, r: 16, check: "bottom sheet");
                c.Rect(M_W / 2.0 - 24, M_H - 252, 48, 4, LINE, null, r: 2);
                var items = new[] { ("Налаштування", (string)null), ("Записатися до ветеринара", "M2"), ("Світла тема", null), ("Закрити", "M1") };
                for (int i = 0; i < items.Length; i++)
                {
                    int y = M_H - 232 + i * 56;
                    c.Rect(16, y, M_CONTENT, 48, items[i].Item2 == "M2" ? "#EEEEEE" : BG, null, r: 8);
                    c.Icon(32, y + 16, 16);
                    c.Text(64, y + 30, items[i].Item1, 15, 600);
                    if (items[i].Item2 != null) c.HotSpot(16, y, M_CONTENT, 48, items[i].Item2);
                }
            }
            return c;
        }

        static Canvas M2()
        {
            var c = new Canvas("M2", M_W, M_H, "M2 · Каталог клінік (390)", "mobile");
            MAppBar(c, "Запис до ветеринара", "M1", false);
            Stepper(c, 1, 16, M_CONTENT, 72, true);
            c.Field(16, 120, M_CONTENT, 48, "🔍  Пошук клініки");
            string[] chips = { "Найближчі", "Рейтинг", "Відгуки" };
            for (int i = 0; i < 3; i++) c.Chip(16 + i * 112, 184, 104, 32, chips[i], i == 0, 12);
            for (int i = 0; i < CLINICS.Length; i++)
            {
                var k = CLINICS[i];
                int y = 232 + i * 80;
                c.Rect(16, y, M_CONTENT, 72, BG, LINE, r: 8, check: "рядок клініки (моб.)");
                c.Img(32, y + 16, 40, 40);
                c.Text(88, y + 30, k.n.Length < 24 ? k.n : k.n.Substring(0, 23) + "…", 14, 700);
                c.Text(88, y + 52, $"★ {k.r} · {k.meta.Split(" · ")[0]}", 12, 400, MUTED);
                c.Text(M_W - 40, y + 42, "›", 22, 400, LINE_DARK, "middle");
                if (i == 0) c.HotSpot(16, y, M_CONTENT, 72, "M3");
            }
            return c;
        }

        static Canvas M3(string state = "selected")
        {
            var c = new Canvas(state == "selected" ? "M3" : "M3e", M_W, M_H, "M3 · Картка клініки та час (390)", "mobile");
            MAppBar(c, "Запис до ветеринара", "M2", false);
            Stepper(c, 2, 16, M_CONTENT, 72, true);
            c.Card(16, 120, M_CONTENT, 104, "картка клініки (моб.)");
            c.Img(32, 136, 72, 72);
            c.Text(120, 160, "ВетКлініка", 16, 800);
            c.Text(120, 180, "«Добрий лікар»", 16, 800);
            c.Text(120, 204, "★ 4,9 · 0,4 км · Сумська, 24", 12, 400, MUTED);
            c.Select(16, 264, M_CONTENT, 48, "середа, 03.12", "Дата прийому");
            c.Text(16, 344, "Час прийому", 13, 600);
            for (int i = 0; i < 16; i++)
            {
                string t = TIMES[i];
                int row = i / 4, k = i % 4;
                double x = Math.Round(MColX(1 + k), 1), y = 352 + row * 56;
                bool busy = BUSY.Contains(t);
                bool sel = state == "selected" && t == "11:00";
                bool bad = state == "error" && t == "10:00";
                c.Rect(x, y, M_COL, 48, sel ? DARK : busy ? "#EEEEEE" : BG, bad ? ERR : sel ? DARK : busy ? LINE : LINE_DARK,
                    bad ? 2 : 1, 6, busy && !bad ? "3 3" : null);
                c.Text(x + M_COL / 2, y + 29, t, 14, 600, sel ? "#FFFFFF" : busy ? "#9E9E9E" : TEXT, "middle");
                c.HotSpot(x, y, M_COL, 48, busy ? "M3e" : "M3");
            }
            if (state == "selected") c.Text(16, 616, "✔ Обрано: ср, 03.12 о 11:00", 14, 700, TEXT);
            else c.Text(16, 616, "⛔ 10:00 — вже заброньовано", 14, 700, ERR);
            c.Text(16, 648, "Ще 8 слотів — прокрутіть нижче", 12, 400, MUTED);
            c.Rect(0, M_H - 80, M_W, 80, BG, LINE, check: "липка панель дії");
            c.Button(16, M_H - 64, M_CONTENT, 48, "Далі →", state == "selected" ? "primary" : "disabled", state == "selected" ? "M4" : null);
            return c;
        }

        static Canvas M4()
        {
            var c = new Canvas("M4", M_W, M_H, "M4 · Форма «Дані тварини» (390)", "mobile");
            MAppBar(c, "Запис до ветеринара", "M3", false);
            Stepper(c, 3, 16, M_CONTENT, 72, true);
            c.Card(16, 120, M_CONTENT, 56, "смуга підсумку (моб.)");
            c.Text(32, 154, "Добрий лікар · ср 03.12 · 11:00", 14, 700);
            c.Field(16, 216, M_CONTENT, 48, "Бублик", "Кличка тварини *", false);
            c.Text(16, 296, "Вид *", 13, 600);
            c.Radio(16, 304, MSpan(2), 48, "Кіт");
            c.Radio(MColX(3), 304, MSpan(2), 48, "Собака", true);
            c.Field(16, 392, M_CONTENT, 48, "Марина К.", "Власник *", false);
            c.Field(16, 480, M_CONTENT, 48, "+380 67 12", "Телефон *", false, "Номер має містити 10–13 цифр");
            c.Text(16, 576, "Скарга (необов'язково)", 13, 600);
            c.Rect(16, 584, M_CONTENT, 136, BG, LINE_DARK, r: 4, check: "поле скарги (моб.)");
            c.Bars(28, 600, new double[] { 280, 200 }, 8);
            c.Rect(0, M_H - 80, M_W, 80, BG, LINE, check: "липка панель дії");
            c.Button(16, M_H - 64, M_CONTENT, 48, "Записатися", "primary", "M5");
            return c;
        }

        static Canvas M5()
        {
            var c = new Canvas("M5", M_W, M_H, "M5 · Підтвердження (390)", "mobile");
            MAppBar(c, "Pet_Pulse_4");
            c.Circle(M_W / 2.0, 176, 32, "#E0E0E0", LINE_DARK);
            c.Text(M_W / 2.0, 186, "✔", 28, 800, DARK, "middle");
            c.Text(M_W / 2.0, 256, "Запис підтверджено", 22, 800, TEXT, "middle");
            c.Card(16, 288, M_CONTENT, 200, "картка деталей");
            var rows = new[] { ("Клініка", "Добрий лікар"), ("Дата", "ср, 03.12 · 11:00"), ("Тварина", "Бублик (собака)"), ("Власник", "Марина К.") };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = 304 + i * 44;
                c.Text(32, y + 24, rows[i].Item1, 13, 400, MUTED);
                c.Text(M_W - 32, y + 24, rows[i].Item2, 14, 700, TEXT, "end");
            }
            c.Button(16, 520, M_CONTENT, 48, "До головного екрана", "primary", "M1");
            MBottomNav(c, 0);
            return c;
        }

        static string CheckGrid(List<Canvas> canvases)
        {
            var lines = new List<string>();
            int bad8 = 0, bad4 = 0, total = 0;
            foreach (var c in canvases.Where(c => c.Device == "desktop"))
            {
                foreach (var e in c.Checked)
                {
                    total++;
                    double[] vals = { e.x, e.y, e.w, e.h };
                    string info = $"{c.Name}: {e.what}: x={F(e.x)} y={F(e.y)} w={F(e.w)} h={F(e.h)}";
                    if (vals.Any(v => Math.Abs(v - Math.Round(v)) > 0.01 || Math.Round(v) % 4 != 0)) { bad4++; lines.Add("  [!4] " + info); }
                    else if (vals.Any(v => Math.Round(v) % 8 != 0)) { bad8++; lines.Add("  [½ ] " + info + " (крок 4 px)"); }
                }
            }
            var head = new List<string>
            {
                $"Перевірено елементів (десктоп): {total}",
                $"Кратні 8 px:   {total - bad8 - bad4}",
                $"Кратні лише 4 px (напівкрок): {bad8}",
                $"НЕ кратні 4 px: {bad4}",
                ""
            };
            return string.Join("\n", head.Concat(lines)) + "\n";
        }

        static string FindLab04()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (var d = dir; d != null; d = d.Parent)
                if (d.Name.Equals("lab-04", StringComparison.OrdinalIgnoreCase)) return d.FullName;
            for (var d = dir; d != null; d = d.Parent)
                if (d.GetFiles("*.slnx").Length > 0 || d.GetFiles("*.sln").Length > 0) return Path.Combine(d.FullName, "lab-04");
            return Path.Combine(Directory.GetCurrentDirectory(), "lab-04");
        }

        static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        public static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            string root = FindLab04();
            string svgDir = Path.Combine(root, "wireframes", "svg");
            string protoDir = Path.Combine(root, "prototype");
            string specDir = Path.Combine(root, "spec");

            var screens = new List<Canvas>
            {
                D1(), D1(true), D2(), D3("empty"), D3("error"), D3("selected"), D4(false), D4(true), D5(),
                M1(), M1(true), M2(), M3("selected"), M3("error"), M4(), M5()
            };

            var files = new Dictionary<string, string>();
            foreach (var c in screens) files[c.Name] = c.Svg(false);

            foreach (var c in screens)
            {
                var g = new Canvas(c.Name + "_grid", c.W, c.H, c.Title + " + сітка", c.Device);
                g.Els = new List<string>(c.Els);
                g.Baseline();
                if (c.Device == "desktop") g.Grid12(); else g.GridMobile();
                g.Legend(c.Device == "desktop" ? "12 колонок × 80, gutter 16, поля 32 · baseline 8 px" : "4 кол. · поля 16 · gutter 16 · 8 px");
                files[g.Name] = g.Svg();
            }

            var spec = D1();
            spec.Dim(0, 20, SIDEBAR, 20, "240");
            spec.Dim(SIDEBAR, 140, X0, 140, "32");
            spec.Dim(X0 + CONTENT_W, 140, D_W, 140, "32");
            spec.Dim(X0 + 760, 0, X0 + 760, 32, "32");
            spec.Dim(X0 + 760, 32, X0 + 760, 72, "40");
            spec.Dim(X0 + 760, 72, X0 + 760, 96, "24");
            spec.Dim(ColX(5) - GUT, 176, ColX(5), 176, "16");
            spec.Dim(X0 + 8, 216, X0 + 8, 232, "16");
            spec.Dim(ColX(11) - 8, 232, ColX(11) - 8, 272, "40");
            spec.Dim(X0 + 560, 416, X0 + 560, 424, "8");
            spec.Dim(X0 + 700, 352, X0 + 700, 416, "64");
            spec.Dim(24, 136, 24, 144, "8");
            spec.Dim(X0 + 160, D_H - 32, X0 + 160, D_H, "32");
            spec.Legend("Redlines: усі розміри в px, кратні 8 (мікро-крок 4)");
            files["D1_spec"] = spec.Svg();

            var z1 = D1();
            z1.ZPath(new (double, double)[] { (72, 44), (X0 + CONTENT_W - 20, 52), (X0 + 40, D_H - 52), (X0 + CONTENT_W - 88, D_H - 52) },
                new[] { "Логотип / контекст", "Меню ≡", "«Обрано: 1»", "«Видалити обране» ⚠" });
            z1.Legend("Z-патерн: 1 → 2 → 3 → 4");
            files["D1_zpattern"] = z1.Svg();

            var z4 = D4(true);
            z4.ZPath(new (double, double)[] { (X0 + 40, 60), (X0 + CONTENT_W - 64, 172), (X0 + 40, D_H - 52), (X0 + CONTENT_W - 88, D_H - 52) },
                new[] { "Заголовок + крок 3/3", "Підсумок + «Змінити»", "* обов'язкові поля", "CTA «Записатися»" });
            z4.Legend("Z-патерн: 1 → 2 → 3 → 4");
            files["D4_zpattern"] = z4.Svg();

            var f2 = D2();
            f2.FBands(new (double, double, double, double, string)[]
            {
                (X0, 200, CONTENT_W, 88, "1-й горизонтальний прохід: перша клініка"),
                (X0, 280, Span(7), 80, "2-й, коротший прохід"),
                (X0, 360, 360, 432, "вертикальний скан лівого краю: назви")
            }, ColX(6), 600);
            f2.Legend("F-патерн: назви клінік вирівняні по лівому краю");
            files["D2_fpattern"] = f2.Svg();

            var g3 = D3("selected");
            g3.Tag(X0, 144, Span(8), 136, "Спільна область: картка клініки");
            g3.Tag(X0 - 4, 420, Span(8) + 8, 160, "Подібність: однакові слоти 80×40");
            g3.Tag(X0 - 4, 304, Span(3) + 8, 72, "Близькість: мітка + поле", right: true);
            g3.Tag(ColX(9), 144, Span(4), 264, "Спільна область: підсумок");
            g3.Legend("Гештальт: близькість 8 < 16 < 24 px");
            files["D3_gestalt"] = g3.Svg();

            foreach (var kv in files) Write(Path.Combine(svgDir, kv.Key + ".svg"), kv.Value);

            string report = CheckGrid(screens);
            Write(Path.Combine(specDir, "grid_check.txt"), report);
            Write(Path.Combine(specDir, "audit_8pt_v1.3.0.csv"), AUDIT_CSV);
            Write(Path.Combine(root, "README.md"), LAB_README);
            Write(Path.Combine(Directory.GetParent(root).FullName, "README.md"), ROOT_README);

            var data = new Dictionary<string, object>();
            foreach (var c in screens)
                data[c.Name] = new { title = c.Title, w = c.W, h = c.H, device = c.Device, svg = files[c.Name], grid = files[c.Name + "_grid"], hot = c.Hotspots };
            var opts = new JsonSerializerOptions { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
            string html = PROTOTYPE_HTML.Replace("/*__DATA__*/null", JsonSerializer.Serialize(data, opts));
            Write(Path.Combine(protoDir, "index.html"), html);

            Console.WriteLine(report.Split("\n\n")[0]);
            Console.WriteLine($"SVG: {files.Count} файлів → {svgDir}");
            Console.WriteLine($"Прототип → {Path.Combine(protoDir, "index.html")}");
            Console.WriteLine("Готово.");
        }

        const string AUDIT_CSV = """
Файл;Елемент;Значення у v1.3.0 (px);Кратність 8;Рішення у вайрфреймах v1.4.0 (px);Обґрунтування
MainWindow.xaml;Ширина бічної панелі;220;ні (27,5×8);240;30 модулів; рівно 1/6 ширини 1440
MainWindow.xaml;Зовнішній відступ робочої області (Grid Margin);25;ні;32;поле 12-колонкової сітки (4×8)
MainWindow.xaml;Внутрішній відступ бічної панелі (DockPanel Margin);15;ні;24;3×8; узгоджено з висотою пунктів меню 40
MainWindow.xaml;Відступ під заголовком розділу (Margin 0,0,0,15);15 (×8 разів);ні;24;заголовок → контент = великий крок
MainWindow.xaml;Padding карток (Padding 15);15 (×6 разів);ні;16;2×8; базовий внутрішній відступ картки
MainWindow.xaml;Padding рядка списку (Padding 12);12 (×5 разів);лише 4 (1,5×8);16;рядок 64 = 16 + 32 + 16
MainWindow.xaml;Висота полів і кнопок (Height 35);35 (×12 разів);ні;40;5×8; ціль кліку ≥ 40 px (закон Фіттса)
MainWindow.xaml;Висота «Про застосунок» / «Вихід»;38;ні;40;єдина висота керуючих елементів
MainWindow.xaml;Висота пунктів бічної панелі;40;так;40;без змін
MainWindow.xaml;Проміжок між пунктами меню (Margin 0,0,0,8);8;так;8;без змін
MainWindow.xaml;Проміжок між полями форми (Margin 0,0,8,0 / 0,0,10,0);8 / 10;частково;16;gutter сітки = 16
MainWindow.xaml;Відступ кнопки «Видалити обране» (Margin 0,10,0,0);10;ні;32;кнопка прив'язана до нижнього поля 32
MainWindow.xaml;Розмір кнопки «Видалити обране»;160×35;ні;176×40;2 колонки сітки × 5 модулів
MainWindow.xaml;Фіксована ширина рядків списку (Width 680);680;так (85×8);1136 (12 колонок);фіксована ширина не адаптується до вікна
MainWindow.xaml;Радіус заокруглення карток (CornerRadius 10 / 12);10 / 12;ні / 4;8;єдиний радіус 8; для полів 4
MainWindow.xaml;Висота карток «Здоров'я та пульс» (UniformGrid Height);165;ні;168;21×8
MainWindow.xaml;Margin карток «Здоров'я» (Margin 5);5 (gap 10);ні;8 (gap 16);gutter 16
VetBookingWindow.xaml;Зовнішній відступ вікна (Grid Margin);25;ні;32;як у головному вікні
VetBookingWindow.xaml;Відступ під заголовком (Margin 0,0,0,14);14;ні;16;2×8
VetBookingWindow.xaml;Padding рядка клініки (Padding 16,12);16 / 12;так / лише 4;16 / 16;рядок 72 = 16 + 40 + 16
VetBookingWindow.xaml;Поле вибору дати;280×36;ні;272×40;3 колонки сітки × 5 модулів
VetBookingWindow.xaml;Проміжок між колонками форми (ColumnDefinition 20);20;ні;16;gutter сітки
VetBookingWindow.xaml;Відступ між підписом кроку і заголовком (Margin 0,6,0,0);6;ні;8;мікро-крок ≥ 4
VetBookingWindow.xaml;Слот часу;Padding 22,10 (≈ 70×36);ні;80×40;ширина слота = ширина колонки 80

""";

        const string LAB_README = """
# Практична робота №4 · Компонування елементів UI (Pet_Pulse_4)

**Дисципліна:** UI/UX дизайн · ХАІ, каф. 603 · 2026
**Виконала:** Велигодська А. С., гр. 621п
**Продукт:** Pet_Pulse_4 — десктопний застосунок (WPF, .NET) для обліку ліків, показників здоров'я й нагадувань для домашніх улюбленців (вихідний код v1.3.0 з ПР №3 — у корені репозиторію).

## Що є в цій теці

| Шлях | Вміст |
|---|---|
| `wireframes/svg/` | 37 Lo-Fi макетів у SVG (відкриваються у браузері, імпортуються у Figma перетягуванням) |
| `prototype/index.html` | **клікабельний Lo-Fi прототип** — відкрити подвійним кліком у браузері |
| `spec/audit_8pt_v1.3.0.csv` | аудит відступів реального XAML v1.3.0 на кратність 8 px |
| `spec/grid_check.txt` | автоматична перевірка кратності 8 / 4 px усіх елементів макетів |
| `WireframeGen/` | консольний застосунок C#, який генерує всі макети, прототип і перевірку сітки |

## Екрани

| Код | Екран | Тип за завданням |
|---|---|---|
| D1 / M1 | Головний екран «Графік та запис ліків» | головний екран |
| D1m / M1m | Те саме + відкрите меню ≡ (на мобільному — Bottom Sheet) | стан |
| D2 / M2 | Каталог клінік, крок 1 з 3 | список / каталог |
| D3 / D3e / D3s, M3 / M3e | Картка клініки й вибір часу, крок 2 з 3 (порожній / помилка / обрано) | детальна картка |
| D4 / D4e, M4 | Форма «Дані тварини», крок 3 з 3 (норма / помилка поля) | форма введення |
| D5 / M5 | Підтвердження запису | стан |

Суфікси файлів: `_grid` — накладена сітка, `_spec` — redlines з розмірами, `_zpattern`, `_fpattern`, `_gestalt` — аналітичні оверлеї.

## Сітка

* **Desktop 1440 × 896:** бічна панель 240, поля 32, робоча область 1136 = 12 колонок × 80 + 11 gutter × 16.
* **Mobile 390 × 844:** 4 гнучкі колонки, поля 16, gutter 16; бічна панель → нижня навігація 64, меню ≡ → Bottom Sheet, кнопка дії — липка панель знизу, цілі дотику 48.
* **Шкала відступів:** 4 · 8 · 16 · 24 · 32 · 40 · 48 · 64 px.

## Як перезібрати

Відкрити рішення у Visual Studio → проєкт `WireframeGen` → «Призначити запускним проєктом» → Ctrl+F5.

## Сценарій прототипу

≡ → «Записатися до ветеринара» → перша клініка → клік по зайнятому слоту (помилка) → вільний слот → «Далі» → «Записатися» (помилка телефону) → «Записатися» → «До головного екрана». Перемикач Desktop/Mobile, сітку і клікабельні зони вмикають у верхній панелі.

""";

        const string ROOT_README = """
# Pet_Pulse_4 4

Навчальний репозиторій з дисципліни «UI/UX дизайн» (ХАІ, 2026), Велигодська А. С., гр. 621п.

* `Pet Pulse 2/`, `Pet Pulse 3.slnx` — вихідний код застосунку Pet_Pulse_4 v1.3.0 (WPF, .NET), перенесений з [Pet-Pulse-3](https://github.com/Anna-00123/Pet-Pulse-3) (ПР №3).
* [`lab-04/`](lab-04/) — ПР №4 «Компонування елементів UI»: Lo-Fi вайрфрейми, 8pt-сітка, адаптив 1440 / 390, клікабельний прототип.

""";

        const string PROTOTYPE_HTML = """
<!DOCTYPE html>
<html lang="uk">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Pet_Pulse_4 · Клікабельний Lo-Fi прототип (ПР №4)</title>
<style>
  :root { --ink:#212121; --muted:#757575; --line:#d0d0d0; --bg:#eceff1; --hot:#1e88e5; }
  * { box-sizing:border-box; }
  body { margin:0; font-family:"Segoe UI", Inter, Arial, sans-serif; background:var(--bg); color:var(--ink); }
  header { position:sticky; top:0; z-index:5; display:flex; flex-wrap:wrap; gap:8px 16px; align-items:center;
           padding:8px 16px; background:#fff; border-bottom:1px solid var(--line); }
  header h1 { font-size:16px; margin:0 8px 0 0; }
  .seg { display:inline-flex; border:1px solid #9e9e9e; border-radius:8px; overflow:hidden; }
  .seg button { border:0; background:#fff; padding:8px 16px; font:inherit; font-size:13px; cursor:pointer; }
  .seg button.on { background:#424242; color:#fff; }
  label.tg { font-size:13px; display:inline-flex; gap:8px; align-items:center; cursor:pointer; }
  select { font:inherit; font-size:13px; padding:4px 8px; border-radius:6px; border:1px solid #9e9e9e; }
  #crumb { font-size:13px; color:var(--muted); margin-left:auto; }
  main { display:flex; justify-content:center; padding:24px 16px 48px; }
  #frame { position:relative; background:#fff; box-shadow:0 8px 32px rgba(0,0,0,.18); border-radius:8px; overflow:hidden; }
  #frame.mobile { border-radius:32px; border:8px solid #263238; }
  #frame svg { display:block; width:100%; height:auto; }
  .hs { position:absolute; cursor:pointer; border-radius:6px; }
  body.showhot .hs, .hs.flash { outline:2px solid var(--hot); background:rgba(30,136,229,.14); }
  .hs.flash { animation: fl .6s ease-out; }
  @keyframes fl { from { background:rgba(30,136,229,.35);} to { background:rgba(30,136,229,0);} }
  footer { text-align:center; font-size:12px; color:var(--muted); padding:0 16px 24px; }
</style>
</head>
<body>
<header>
  <h1>Pet_Pulse_4 · Lo-Fi прототип</h1>
  <div class="seg" id="dev">
    <button data-d="desktop" class="on">Desktop 1440</button>
    <button data-d="mobile">Mobile 390</button>
  </div>
  <label class="tg"><input type="checkbox" id="grid"> Сітка 8pt / колонки</label>
  <label class="tg"><input type="checkbox" id="hot"> Показати клікабельні зони</label>
  <select id="jump" aria-label="Перейти до екрана"></select>
  <span id="crumb"></span>
</header>
<main><div id="frame"></div></main>
<footer>Клікніть по екрану: синім підсвітяться активні зони (як у Figma). Сценарій: ≡ → «Записатися до ветеринара» → клініка → час → дані → підтвердження.</footer>
<script>
const DATA = /*__DATA__*/null;
const START = { desktop: "D1", mobile: "M1" };
let device = "desktop", cur = "D1";
const frame = document.getElementById("frame");
const jump = document.getElementById("jump");

function fillJump() {
  jump.innerHTML = "";
  Object.entries(DATA).filter(([k, v]) => v.device === device).forEach(([k, v]) => {
    const o = document.createElement("option"); o.value = k; o.textContent = v.title; jump.appendChild(o);
  });
  jump.value = cur;
}

function show(id) {
  const s = DATA[id]; if (!s) return;
  if (s.device !== device) { device = s.device; syncDev(); }
  cur = id;
  const maxW = Math.min(s.w, window.innerWidth - 48);
  frame.className = s.device === "mobile" ? "mobile" : "";
  frame.style.width = maxW + (s.device === "mobile" ? 16 : 0) + "px";
  frame.innerHTML = document.getElementById("grid").checked ? s.grid : s.svg;
  const k = maxW / s.w;
  s.hot.forEach(h => {
    const a = document.createElement("div");
    a.className = "hs"; a.title = "→ " + h.to;
    Object.assign(a.style, { left: h.x * k + "px", top: h.y * k + "px", width: h.w * k + "px", height: h.h * k + "px" });
    a.onclick = e => { e.stopPropagation(); go(h.to); };
    frame.appendChild(a);
  });
  document.getElementById("crumb").textContent = s.title;
  jump.value = id;
  history.replaceState(null, "", "#" + id);
}

function go(id) { if (DATA[id]) show(id); }

frame.addEventListener("click", () => {
  frame.querySelectorAll(".hs").forEach(h => { h.classList.remove("flash"); void h.offsetWidth; h.classList.add("flash"); });
});

function syncDev() {
  document.querySelectorAll("#dev button").forEach(b => b.classList.toggle("on", b.dataset.d === device));
  fillJump();
}
document.querySelectorAll("#dev button").forEach(b => b.onclick = () => {
  device = b.dataset.d; syncDev(); show(START[device]);
});
document.getElementById("grid").onchange = () => show(cur);
document.getElementById("hot").onchange = e => document.body.classList.toggle("showhot", e.target.checked);
jump.onchange = () => show(jump.value);
window.addEventListener("resize", () => show(cur));

const fromHash = location.hash.slice(1);
cur = DATA[fromHash] ? fromHash : "D1";
device = DATA[cur].device;
syncDev(); show(cur);
</script>
</body>
</html>
""";
    }
}
