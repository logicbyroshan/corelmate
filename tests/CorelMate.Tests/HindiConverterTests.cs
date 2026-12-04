using System;
using System.Collections.Generic;
using System.Linq;
using CorelMate.HindiConverter.Core;
using CorelMate.HindiConverter.Data;
using CorelMate.HindiConverter.Profiles;

namespace CorelMate.Tests;

public static class HindiConverterTests
{
    public static void RunAll()
    {
        var engine = new ConversionEngine();
        var registry = engine.Registry;

        Console.WriteLine("Running Universal Hindi Converter test suite...");

        // 1. Registry & Compatibility Matrix Verification
        var profiles = registry.GetAllProfiles();
        if (profiles.Count < 8)
            throw new InvalidOperationException($"Expected at least 8 profiles, got {profiles.Count}.");

        var matrix = registry.BuildCompatibilityMatrix();
        if (matrix.Count == 0)
            throw new InvalidOperationException("Compatibility matrix should not be empty.");
        if (!matrix.Any(e => e.Status == "Unsupported"))
            throw new InvalidOperationException("Compatibility matrix must honestly report unsupported variants (e.g. Abbasi Symbol PUA).");

        // 2. Kruti Dev 010 <-> Unicode Verified Vectors & Round-Trips
        foreach (var vec in HindiTestVectors.All)
        {
            if (!string.IsNullOrEmpty(vec.KrutiDev010))
            {
                var toUni = engine.Convert(new ConversionRequest
                {
                    InputText = vec.KrutiDev010!,
                    SourceProfileId = KrutiDev010Profile.ProfileId,
                    DestinationProfileId = UnicodeDevanagariProfile.ProfileId
                });
                AssertEqual($"KrutiDev010->Unicode [{vec.Name}]", vec.UnicodeText, toUni.OutputText);

                // Round-trip Unicode -> KrutiDev010 -> Unicode
                var backToKd = engine.Convert(new ConversionRequest
                {
                    InputText = vec.UnicodeText,
                    SourceProfileId = UnicodeDevanagariProfile.ProfileId,
                    DestinationProfileId = KrutiDev010Profile.ProfileId
                });
                var roundTripUni = engine.Convert(new ConversionRequest
                {
                    InputText = backToKd.OutputText,
                    SourceProfileId = KrutiDev010Profile.ProfileId,
                    DestinationProfileId = UnicodeDevanagariProfile.ProfileId
                });
                AssertEqual($"Round-trip Unicode->KD010->Unicode [{vec.Name}]", vec.UnicodeText, roundTripUni.OutputText);
            }
        }

        // 3. DevLys 010 <-> Unicode & Kruti Dev <-> DevLys (via canonical intermediate)
        var devLysSample = "प्रिंटिंग और डिज़ाइन के क्षेत्र में हिंदी फ़ॉन्ट रूपांतरण।";
        var uniToDevLys = engine.Convert(new ConversionRequest
        {
            InputText = devLysSample,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = DevLys010Profile.ProfileId
        });
        var devLysToUni = engine.Convert(new ConversionRequest
        {
            InputText = uniToDevLys.OutputText,
            SourceProfileId = DevLys010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Round-trip Unicode->DevLys010->Unicode", devLysSample, devLysToUni.OutputText);

        var devLysToKd = engine.Convert(new ConversionRequest
        {
            InputText = uniToDevLys.OutputText,
            SourceProfileId = DevLys010Profile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        AssertEqual("DevLys010->KrutiDev010 canonical intermediate", devLysSample, devLysToKd.CanonicalUnicode);

        // 4. Shree Dev 0714 <-> Unicode Verified Vectors & Round-Trips
        foreach (var vec in HindiTestVectors.All)
        {
            if (!string.IsNullOrEmpty(vec.ShreeDev0714))
            {
                var sdToUni = engine.Convert(new ConversionRequest
                {
                    InputText = vec.ShreeDev0714!,
                    SourceProfileId = ShreeDev0714Profile.ProfileId,
                    DestinationProfileId = UnicodeDevanagariProfile.ProfileId
                });
                AssertEqual($"ShreeDev0714->Unicode [{vec.Name}]", vec.UnicodeText, sdToUni.OutputText);
            }
        }

        var shreePassage = "किताब हिंदी शिक्षा विकास धर्म कर्म सूर्य प्रकाश विद्यालय।";
        var uniToSd = engine.Convert(new ConversionRequest
        {
            InputText = shreePassage,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = ShreeDev0714Profile.ProfileId
        });
        var sdRoundTrip = engine.Convert(new ConversionRequest
        {
            InputText = uniToSd.OutputText,
            SourceProfileId = ShreeDev0714Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Round-trip Unicode->ShreeDev0714->Unicode", shreePassage, sdRoundTrip.OutputText);

        // Legacy-to-Legacy: Shree Dev 0714 -> Kruti Dev 010 -> Unicode
        var sdToKd = engine.Convert(new ConversionRequest
        {
            InputText = uniToSd.OutputText,
            SourceProfileId = ShreeDev0714Profile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        var sdToKdToUni = engine.Convert(new ConversionRequest
        {
            InputText = sdToKd.OutputText,
            SourceProfileId = KrutiDev010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Legacy-to-Legacy ShreeDev0714->KrutiDev010->Unicode", shreePassage, sdToKdToUni.OutputText);

        // 5. Shree Lipi Classic (distinct encoding from Shree Dev 0714!)
        var slSample = "भारत के प्रकाश में किताब और विद्यालय।";
        var uniToSl = engine.Convert(new ConversionRequest
        {
            InputText = slSample,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = ShreeLipiProfile.ProfileId
        });
        if (uniToSl.OutputText == uniToSd.OutputText)
            throw new InvalidOperationException("Shree Lipi Classic and Shree Dev 0714 must remain distinct encodings.");
        var slBack = engine.Convert(new ConversionRequest
        {
            InputText = uniToSl.OutputText,
            SourceProfileId = ShreeLipiProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Round-trip Unicode->ShreeLipiClassic->Unicode", slSample, slBack.OutputText);

        // 6. Chanakya <-> Unicode & Round-Trips (including C1 half-consonants ख्/फ्/भ्/म् and Reph/Short-i)
        var chanakyaSample = "अ आ इ ई उ ऊ ए ऐ ओ औ किताब धर्म कर्म प्रकाश ख्याल भारत २०२६।";
        var uniToCh = engine.Convert(new ConversionRequest
        {
            InputText = chanakyaSample,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = ChanakyaProfile.ProfileId
        });
        var chBack = engine.Convert(new ConversionRequest
        {
            InputText = uniToCh.OutputText,
            SourceProfileId = ChanakyaProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Round-trip Unicode->Chanakya->Unicode", chanakyaSample, chBack.OutputText);

        // Chanakya -> Kruti Dev 010 -> Unicode
        var chToKd = engine.Convert(new ConversionRequest
        {
            InputText = uniToCh.OutputText,
            SourceProfileId = ChanakyaProfile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        var chToKdToUni = engine.Convert(new ConversionRequest
        {
            InputText = chToKd.OutputText,
            SourceProfileId = KrutiDev010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Legacy-to-Legacy Chanakya->KrutiDev010->Unicode", chanakyaSample, chToKdToUni.OutputText);

        // 7. Abbasi Standard vs Abbasi Akshar vs Abbasi Symbol PUA (Unsupported Guard)
        var abbasiStdSample = "किताब हिंदी शिक्षा विकास धर्म कर्म प्रकाश।";
        var uniToAbbStd = engine.Convert(new ConversionRequest
        {
            InputText = abbasiStdSample,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = AbbasiProfile.StandardProfileId
        });
        var abbStdBack = engine.Convert(new ConversionRequest
        {
            InputText = uniToAbbStd.OutputText,
            SourceProfileId = AbbasiProfile.StandardProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Round-trip Unicode->AbbasiStandard->Unicode", abbasiStdSample, abbStdBack.OutputText);

        // Verify Abbasi Standard honestly flags unsupported Devanagari digits rather than silently deleting them
        var abbasiDigitCheck = engine.Convert(new ConversionRequest
        {
            InputText = "भारत २०२६",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = AbbasiProfile.StandardProfileId
        });
        if (!abbasiDigitCheck.Report.HasWarnings || abbasiDigitCheck.Report.UnmappedCharacterCount == 0)
            throw new InvalidOperationException("Abbasi Standard must warn & preserve unsupported Devanagari digits ०..९.");
        if (!abbasiDigitCheck.OutputText.Contains("२०२६"))
            throw new InvalidOperationException("Abbasi Standard must preserve unsupported characters instead of deleting them.");

        // Verify Abbasi Akshar natively handles Devanagari digits via ASCII 0..9!
        var abbasiAksharDigits = engine.Convert(new ConversionRequest
        {
            InputText = "भारत २०२६",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = AbbasiProfile.AksharProfileId
        });
        if (!abbasiAksharDigits.OutputText.Contains("2026"))
            throw new InvalidOperationException($"Abbasi Akshar should encode २०२६ as ASCII 2026, got '{abbasiAksharDigits.OutputText}'.");
        var abbasiAksharBack = engine.Convert(new ConversionRequest
        {
            InputText = abbasiAksharDigits.OutputText,
            SourceProfileId = AbbasiProfile.AksharProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Round-trip Unicode->AbbasiAkshar->Unicode (with digits)", "भारत २०२६", abbasiAksharBack.OutputText);

        // Verify Abbasi Symbol PUA is blocked safely as Unsupported (never fabricates output)
        var puaBlocked = engine.Convert(new ConversionRequest
        {
            InputText = "\uF064\uF06B",
            SourceProfileId = AbbasiProfile.SymbolPuaProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        if (puaBlocked.Success || !puaBlocked.Report.HasError)
            throw new InvalidOperationException("Abbasi Symbol PUA unverified profile must refuse silent conversion.");

        // 8. Auto-Detection & Ambiguity Protection
        var detUni = engine.Detector.Detect("हिंदी पाठ रूपांतरण");
        if (detUni.RecommendedProfileId != UnicodeDevanagariProfile.ProfileId || detUni.IsAmbiguous)
            throw new InvalidOperationException("AutoDetector failed to identify clear Unicode Devanagari.");

        var detByFont = engine.Detector.Detect("Hkkjr", "DevLys 010");
        if (detByFont.RecommendedProfileId != DevLys010Profile.ProfileId || detByFont.IsAmbiguous)
            throw new InvalidOperationException("AutoDetector failed to match explicit DevLys 010 font hint.");

        var detAmbiguous = engine.Detector.Detect("fdrkc fganh");
        if (!detAmbiguous.IsAmbiguous)
            throw new InvalidOperationException("AutoDetector must mark overlapping Kruti Dev / DevLys / Abbasi text as ambiguous when no font hint is given.");

        // Uncertain auto-detect must NOT silently convert when AllowUncertainAutoDetect is false
        var guardedAuto = engine.Convert(new ConversionRequest
        {
            InputText = "fdrkc fganh",
            SourceProfileId = "auto",
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId,
            AllowUncertainAutoDetect = false
        });
        if (guardedAuto.Success)
            throw new InvalidOperationException("Engine must block uncertain auto-detection when AllowUncertainAutoDetect is false.");

        // 9. Multi-Paragraph & Mixed-Content Preservation + Colon Ambiguity Guard
        var multiPara = "पहला अनुच्छेद - धर्म और कर्म।\n\nदूसरा अनुच्छेद - शिक्षा एवं विज्ञान।";
        var mpKd = engine.Convert(new ConversionRequest
        {
            InputText = multiPara,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        var mpBack = engine.Convert(new ConversionRequest
        {
            InputText = mpKd.OutputText,
            SourceProfileId = KrutiDev010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("Multi-paragraph round-trip", multiPara, mpBack.OutputText);

        var colonCheck = engine.Convert(new ConversionRequest
        {
            InputText = "विषय: हिंदी",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        if (!colonCheck.Success || colonCheck.Report.AmbiguousMappingCount == 0 || colonCheck.OutputText.Contains(":"))
        {
            throw new InvalidOperationException("Colon in Unicode->KrutiDev must map safely to '%' with ambiguity warning instead of rendering as रू.");
        }

        // 10. English / Hinglish Phonetic -> Unicode & Legacy Fonts + Latin Font AutoDetector Guard
        var engToUni = engine.Convert(new ConversionRequest
        {
            InputText = "namaste bharat, roshan sharma!",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("English->Unicode phonetic", "नमस्ते भारत, रोशन शर्मा!", engToUni.OutputText);

        var engToKd = engine.Convert(new ConversionRequest
        {
            InputText = "namaste bharat",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        var engKdBack = engine.Convert(new ConversionRequest
        {
            InputText = engToKd.OutputText,
            SourceProfileId = KrutiDev010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("English->KrutiDev010->Unicode", "नमस्ते भारत", engKdBack.OutputText);

        var engToShree = engine.Convert(new ConversionRequest
        {
            InputText = "hindi shiksha",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = ShreeDev0714Profile.ProfileId
        });
        if (!engToShree.Success || string.IsNullOrWhiteSpace(engToShree.OutputText))
            throw new InvalidOperationException("English->ShreeDev0714 conversion failed.");

        var detArial = engine.Detector.Detect("namaste bharat", "Arial");
        if (detArial.RecommendedProfileId != EnglishPhoneticProfile.ProfileId || detArial.IsAmbiguous)
            throw new InvalidOperationException("AutoDetector must classify Arial text as English (Type in Hindi), not Kruti Dev.");

        Console.WriteLine($"All Universal Hindi Converter tests passed ({HindiTestVectors.All.Count} test vectors + round-trips + legacy-to-legacy + English phonetic + loss/ambiguity guards).");
    }

    private static void AssertEqual(string label, string expected, string actual)
    {
        if (!string.Equals(expected, actual, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Assertion failed for {label}.\n  Expected: {expected}\n  Actual:   {actual}");
        }
    }
}
