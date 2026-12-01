using UnityEngine;

public enum BoneChapter
{
    Trex,
    Triceratops
}

/// <summary>
/// One page of the reference atlas. Pages are shown in two chapters:
/// Tyrannosaurus rex first, then Triceratops. Playable pages can be selected
/// as an identification; reference pages are read-only.
/// </summary>
public class BonePage
{
    public string id;
    public BoneChapter chapter;
    public string title;
    public string latin;
    public string epoch;
    public string description;
    public string tagTitle;
    public bool playable;
    public bool reference;
    public bool skull;
    public Vector3 prepEuler;

    public string SpeciesName
    {
        get { return chapter == BoneChapter.Trex ? "ТИРАННОЗАВР" : "ТРИЦЕРАТОПС"; }
    }

    public string ChapterName
    {
        get { return chapter == BoneChapter.Trex ? "ТИРАННОЗАВР" : "ТРИЦЕРАТОПС"; }
    }

    public string TagText
    {
        get { return string.IsNullOrEmpty(tagTitle) ? title.ToUpperInvariant() : tagTitle; }
    }
}

/// <summary>
/// Single source of truth for the 22 atlas pages and the 16 cleanable bones.
/// Atlas textures live in Resources/Atlas, bone prefabs in Resources/Bones.
/// </summary>
public static class BoneCatalog
{
    public static readonly BonePage[] Pages =
    {
        // ---------------------------------------------------------- T. rex
        Page("trex_skull", BoneChapter.Trex, "Череп",
            "Массивный череп с крупными глазницами, мощной черепной коробкой и рядом конических зубов. Один из самых узнаваемых элементов скелета тираннозавра.",
            "ЧЕРЕП\nТИРАННОЗАВР", true, false, true, new Vector3(10f, 180f, 0f)),
        Page("trex_jaw", BoneChapter.Trex, "Нижняя челюсть",
            "Парная нижняя челюсть с зубным рядом и сочленением с черепом. Показывает хищнический аппарат и характерный профиль морды.",
            "НИЖНЯЯ ЧЕЛЮСТЬ\nТИРАННОЗАВР", true, false, false, new Vector3(10f, 180f, 0f)),
        Page("trex_ilium_l", BoneChapter.Trex, "Подвздошная кость — левая",
            "Левая пластина таза, к которой крепилась мощная мускулатура задних конечностей. Парная кость; сравнивайте с правой страницей.",
            "ПОДВЗДОШНАЯ\nЛЕВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_ilium_r", BoneChapter.Trex, "Подвздошная кость — правая",
            "Правая пластина таза. Вместе с левой подвздошной костью образует тазовый пояс и опору для ног.",
            "ПОДВЗДОШНАЯ\nПРАВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_femur_l", BoneChapter.Trex, "Бедренная кость — левая",
            "Левая бедренная кость — самая крупная кость задней конечности. Выраженные головка и мыщелки выдавали мощную мускулатуру.",
            "БЕДРЕННАЯ\nЛЕВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_femur_r", BoneChapter.Trex, "Бедренная кость — правая",
            "Правая бедренная кость. Парная кость задней конечности; сравните её с левой страницей.",
            "БЕДРЕННАЯ\nПРАВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_tibia_l", BoneChapter.Trex, "Большая берцовая кость — левая",
            "Левая большеберцовая кость голени. Длинная и прочная, она передавала вес тела на стопу; рядом видна тонкая малая берцовая кость.",
            "БОЛЬШАЯ БЕРЦОВАЯ\nЛЕВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_tibia_r", BoneChapter.Trex, "Большая берцовая кость — правая",
            "Правая большеберцовая кость. Парная кость голени; вместе с бедренной и стопой образует рычаг задней конечности.",
            "БОЛЬШАЯ БЕРЦОВАЯ\nПРАВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_foot_l", BoneChapter.Trex, "Стопа — левая",
            "Левая стопа тираннозавра с плюсневыми костями и фалангами. Опорная кость задней конечности; сравните с правой стопой.",
            "СТОПА\nЛЕВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_foot_r", BoneChapter.Trex, "Стопа — правая",
            "Правая стопа тираннозавра. Парная кость; вместе с левой стопой показывает, как вес тела передавался на пальцы.",
            "СТОПА\nПРАВАЯ · ТИРАННОЗАВР", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trex_skeleton", BoneChapter.Trex, "Полный скелет",
            "Справочная страница: общий план скелета тираннозавра, пропорции черепа, таза, задних конечностей и хвоста.",
            "ПОЛНЫЙ СКЕЛЕТ\nТИРАННОЗАВР", false, true, false, Vector3.zero),
        Page("trex_rib_1", BoneChapter.Trex, "Ребро I",
            "Справочная страница: изогнутое ребро грудной клетки тираннозавра. В чистку не поступает.",
            "РЕБРО I\nТИРАННОЗАВР", false, true, false, Vector3.zero),
        Page("trex_rib_2", BoneChapter.Trex, "Ребро II",
            "Справочная страница: ребро грудной клетки. Показывает форму и изгиб рёберного каркаса.",
            "РЕБРО II\nТИРАННОЗАВР", false, true, false, Vector3.zero),
        Page("trex_rib_3", BoneChapter.Trex, "Ребро III",
            "Справочная страница: небольшое ребро из переднего отдела грудной клетки. В чистку не поступает.",
            "РЕБРО III\nТИРАННОЗАВР", false, true, false, Vector3.zero),

        // ------------------------------------------------------ Triceratops
        Page("trike_skull", BoneChapter.Triceratops, "Череп с воротником",
            "Череп трицератопса с костным воротником и тремя рогами. Воротник защищал шею и служил для демонстрации; рога — главный признак рода.",
            "ЧЕРЕП С ВОРОТНИКОМ\nТРИЦЕРАТОПС", true, false, true, new Vector3(8f, 180f, 0f)),
        Page("trike_jaw", BoneChapter.Triceratops, "Нижняя челюсть",
            "Нижняя челюсть с зубной батареей для срезания растительности. Плотный ряд зубов работал как ножницы.",
            "НИЖНЯЯ ЧЕЛЮСТЬ\nТРИЦЕРАТОПС", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trike_forelimb_l", BoneChapter.Triceratops, "Передняя конечность — левая",
            "Левая передняя конечность: плечевой пояс, плечо, предплечье и кисть. Конечность собрана целиком.",
            "ПЕРЕДНЯЯ КОНЕЧНОСТЬ\nЛЕВАЯ · ТРИЦЕРАТОПС", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trike_forelimb_r", BoneChapter.Triceratops, "Передняя конечность — правая",
            "Правая передняя конечность. Парная конечность; сравните её с левой страницей.",
            "ПЕРЕДНЯЯ КОНЕЧНОСТЬ\nПРАВАЯ · ТРИЦЕРАТОПС", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trike_hindlimb_l", BoneChapter.Triceratops, "Задняя конечность — левая",
            "Левая задняя конечность: бедро, голень и стопа. Мощная опора тела трицератопса.",
            "ЗАДНЯЯ КОНЕЧНОСТЬ\nЛЕВАЯ · ТРИЦЕРАТОПС", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trike_hindlimb_r", BoneChapter.Triceratops, "Задняя конечность — правая",
            "Правая задняя конечность. Парная конечность; сравните с левой.",
            "ЗАДНЯЯ КОНЕЧНОСТЬ\nПРАВАЯ · ТРИЦЕРАТОПС", true, false, false, new Vector3(8f, 180f, 0f)),
        Page("trike_ribs", BoneChapter.Triceratops, "Рёбра",
            "Справочная страница: рёбра и грудная клетка трицератопса. В чистку не поступают.",
            "РЁБРА\nТРИЦЕРАТОПС", false, true, false, Vector3.zero),
        Page("trike_tail", BoneChapter.Triceratops, "Хвостовой отдел",
            "Справочная страница: хвостовой отдел позвоночника трицератопса. В чистку не поступает.",
            "ХВОСТОВОЙ ОТДЕЛ\nТРИЦЕРАТОПС", false, true, false, Vector3.zero)
    };

    public static int Count { get { return Pages.Length; } }

    public static BonePage Get(string id)
    {
        for (int i = 0; i < Pages.Length; i++)
            if (Pages[i].id == id) return Pages[i];
        return null;
    }

    public static BonePage[] PlayablePages()
    {
        int n = 0;
        for (int i = 0; i < Pages.Length; i++) if (Pages[i].playable) n++;
        var result = new BonePage[n];
        int k = 0;
        for (int i = 0; i < Pages.Length; i++) if (Pages[i].playable) result[k++] = Pages[i];
        return result;
    }

    public static int IndexOf(string id)
    {
        for (int i = 0; i < Pages.Length; i++) if (Pages[i].id == id) return i;
        return 0;
    }

    static BonePage Page(string id, BoneChapter chapter, string title, string description,
        string tagTitle, bool playable, bool reference, bool skull, Vector3 prepEuler)
    {
        return new BonePage
        {
            id = id,
            chapter = chapter,
            title = title,
            latin = chapter == BoneChapter.Trex ? "Tyrannosaurus rex" : "Triceratops horridus",
            epoch = "Поздний мел · 68–66 млн лет",
            description = description,
            tagTitle = tagTitle,
            playable = playable,
            reference = reference,
            skull = skull,
            prepEuler = prepEuler
        };
    }
}
