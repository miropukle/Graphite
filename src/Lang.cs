// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System;
using System.IO;
using System.ComponentModel;
using System.Globalization;
using System.Threading;

// Read the language independently of controller profiles. The
// launcher can rebuild itself after a language change, before the
// controller windows are created. CHECK selects its language from
// the environment without requiring a saved user preference.
static class Lang {
    static readonly string FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Graphite", "language.txt");
    public static bool Ru { get; private set; }
    static Lang() {
#if CHECK
        Ru = Environment.GetEnvironmentVariable("GRAPHITE_CHECK_LANG") == "ru";
#else
        try { Ru = File.Exists(FileName) && File.ReadAllText(FileName).Trim() == "ru"; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
#endif
    }
    public static void Apply() {
        var c = CultureInfo.GetCultureInfo(Ru ? "ru-RU" : "en-US");
        Thread.CurrentThread.CurrentUICulture = c;
        CultureInfo.DefaultThreadCurrentUICulture = c;
    }
    public static void Save(bool ru) {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        File.WriteAllText(FileName, ru ? "ru" : "en");
        Ru = ru;
        Apply();
    }
    public static string T(string ru, string en) { return Ru ? ru : en; }
    public static string Choice(object value) {
        string key = value.ToString();
        if (Ru) return key;
        switch (key) {
            case "Кнопка": return "Executor button";
            case "Уровень": return "Executor level";
            case "Макрос": return "Macro";
            case "Команда": return "Command";
            case "КнопкиНазад": return "Previous button page";
            case "КнопкиВперёд": return "Next button page";
            case "ФейдерыНазад": return "Previous fader page";
            case "ФейдерыВперёд": return "Next fader page";
            case "Отключено": return "Disabled";
            case "ЭнкодерMA": return "MA encoder";
            case "Диммер": return "Dimmer";
            case "КлавишаMA": return "MA key";
            case "КлавишаOnPC": return "onPC shortcut";
            case "АтрибутMA": return "MA attribute";
            case "ЭнкодерExec": return "Executor encoder";
            case "Фиксировано": return "Fixed";
            case "Velocity_AT": return "Velocity + aftertouch";
            case "Вернуть": return "Restore";
            case "Ноль": return "Zero";
            case "Оставить": return "Hold";
            case "Стандарт": return "Default";
            case "Профиль": return "Profile";
            case "Страница": return "Page";
            case "Следующая": return "Next";
            case "Предыдущая": return "Previous";
            default: return key;
        }
    }
#if CHECK
    public static void Check() {
        var props = TypeDescriptor.GetProperties(typeof(Deck<ASlot>.Orca.Map));
        var action = props["Action"];
        if (action.DisplayName != T("Действие","Action")) throw new Exception("Property label");
        foreach (var name in new[]{"Action","Touch","End"}) {
            var prop = props[name];
            foreach (var v in Enum.GetValues(prop.PropertyType)) {
                string shown = prop.Converter.ConvertToString(v);
                if (shown != Choice(v) || !v.Equals(prop.Converter.ConvertFromString(shown))) throw new Exception(name+" translation");
            }
        }
        Console.WriteLine(Ru ? "Russian UI OK" : "English UI OK");
    }
#endif
}

// PropertyGrid needs a reversible mapping between enum values and
// localized display text. Preserve the underlying values so changing
// language never requires rewriting the saved MIDI assignments.
public sealed class UiChoice : EnumConverter {
    public UiChoice(Type type) : base(type) {}
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type dest) {
        if (value != null && dest == typeof(string)) return Lang.Choice(value);
        return base.ConvertTo(context,culture,value,dest);
    }
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) {
        if (value is string) foreach (var v in Enum.GetValues(EnumType)) if (Lang.Choice(v) == (string)value) return v;
        return base.ConvertFrom(context,culture,value);
    }
}
sealed class UiNameAttribute : DisplayNameAttribute {
    public UiNameAttribute(string ru,string en) : base(Lang.T(ru,en)) {}
}
sealed class UiHelpAttribute : DescriptionAttribute {
    public UiHelpAttribute(string ru,string en) : base(Lang.T(ru,en)) {}
}
sealed class UiGroupAttribute : CategoryAttribute {
    public UiGroupAttribute(string ru,string en) : base(Lang.T(ru,en)) {}
}
