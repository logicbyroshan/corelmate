using System.Collections.Generic;

namespace CorelMate.HindiConverter.Data;

public sealed class HindiTestVector
{
    public HindiTestVector(string name, string category, string unicodeText, string? krutiDev010 = null, string? shreeDev0714 = null, string? chanakya = null)
    {
        Name = name;
        Category = category;
        UnicodeText = unicodeText;
        KrutiDev010 = krutiDev010;
        ShreeDev0714 = shreeDev0714;
        Chanakya = chanakya;
    }

    public string Name { get; }
    public string Category { get; }
    public string UnicodeText { get; }
    public string? KrutiDev010 { get; }
    public string? ShreeDev0714 { get; }
    public string? Chanakya { get; }
}

public static class HindiTestVectors
{
    public static IReadOnlyList<HindiTestVector> All { get; } = new[]
    {
        new HindiTestVector(
            "Independent Vowels",
            "Vowels",
            "अ आ इ ई उ ऊ ऋ ए ऐ ओ औ",
            krutiDev010: "v vk b bZ m Å _ , ,s vks vkS",
            shreeDev0714: "A Am B B© C D F E Eo Amo Am¡",
            chanakya: "¥ ¥æ § §ü © ª¤ « ° °ð ¥ô ¥õ"),

        new HindiTestVector(
            "Core Consonants (Ka-varga to Ha)",
            "Consonants",
            "क ख ग घ च छ ज झ ट ठ ड ढ ण त थ द ध न प फ ब भ म य र ल व श ष स ह",
            krutiDev010: "d [k x ?k p N t > V B M < .k r Fk n /k u i Q c Hk e ; j y o 'k \"k l g"),

        new HindiTestVector(
            "Matras & Pre-base Short-i",
            "Matras",
            "किताब हिंदी शिक्षा विकास",
            krutiDev010: "fdrkc fganh f'k{kk fodkl",
            shreeDev0714: "{H$Vm~ {h§Xr {ejm {dH$mg"),

        new HindiTestVector(
            "Half Letters & Conjuncts",
            "Conjuncts",
            "क्षमा त्रिशूल ज्ञान श्रम विद्यालय युद्ध भक्त उत्तर",
            krutiDev010: "{kek f='kwy Kku Je fo|ky; ;q) HkDr mÙkj"),

        new HindiTestVector(
            "Reph Placement",
            "Reph",
            "धर्म कर्म सूर्य कार्य पूर्व आशीर्वाद",
            krutiDev010: "/keZ deZ lw;Z dk;Z iwoZ vk'khokZn"),

        new HindiTestVector(
            "Rakar & Special R-Forms",
            "Rakar",
            "प्रकाश क्रम राष्ट्र ट्रक ड्रम गुरु रूप",
            krutiDev010: "çdk'k Øe jk\"Vª Vªd Mªe xq# :i"),

        new HindiTestVector(
            "Nukta Characters",
            "Nukta",
            "क़लम ख़बर ग़ज़ल ज़रूरी फ़ैसला सड़क पढ़ाई",
            krutiDev010: "d+ye [k+cj x+t+y t+:jh Q+Slyk lM+d i<+kbZ"),

        new HindiTestVector(
            "Devanagari Numbers & Punctuation",
            "NumbersPunctuation",
            "भारत २०२६ में प्रगति कर रहा है। क्या आप तैयार हैं?",
            krutiDev010: "Hkkjr „å„ˆ esa çxfr dj jgk gSA D;k vki rS;kj gSa\\"),

        new HindiTestVector(
            "Multi-Sentence Formal Passage",
            "Passage",
            "प्रिंटिंग और डिज़ाइन के क्षेत्र में हिंदी फ़ॉन्ट रूपांतरण एक महत्वपूर्ण कार्य है।\nकोरलमेट के माध्यम से अब सभी प्रकार के हिंदी पाठ को सुरक्षित रूप से बदला जा सकता है।")
    };
}
