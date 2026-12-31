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

        // 1. Registry & Compatibility Matrix Verification (Strictly 5 active systems: Unicode, DevLys, ShreeDev, ShreeLipi, KrutiDev)
        var profiles = registry.GetAllProfiles();
        if (profiles.Count != 5)
            throw new InvalidOperationException($"Expected strictly 5 active profiles, got {profiles.Count}: {string.Join(", ", profiles.Select(p => p.DisplayName))}");

        var matrix = registry.BuildCompatibilityMatrix();
        if (matrix.Count != 20)
            throw new InvalidOperationException($"Expected 20 compatibility matrix edges across 5 profiles, got {matrix.Count}.");
        if (matrix.Any(e => e.Status != "Verified"))
            throw new InvalidOperationException("All 5 active core profiles must report Verified bidirectional support.");

        // 1b. Standalone safety check: unverified profiles must block silent conversion
        var safetyRegistry = new EncodingRegistry();
        safetyRegistry.Register(UnicodeDevanagariProfile.Create());
        safetyRegistry.Register(new EncodingProfile
        {
            Id = "test_pua_unsupported",
            DisplayName = "Symbol PUA (Unsupported)",
            Family = "Test",
            SupportsDecode = false,
            SupportsEncode = false,
            VerificationStatus = VerificationStatus.UnverifiedUnsupported,
            VerificationNotes = "Symbol PUA encoding is intentionally unsupported."
        });
        var safetyMatrix = safetyRegistry.BuildCompatibilityMatrix();
        if (!safetyMatrix.Any(e => e.Status == "Unsupported"))
            throw new InvalidOperationException("Compatibility matrix must honestly report unsupported variants when present.");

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

        // 5b. Verified Real-Font Regression Suite (jks->रो, TTF-verified KrutiDev/DevLys conjuncts, ShreeDev0714 stem joiners, ShreeLipi)
        var kdRo = engine.Convert(new ConversionRequest
        {
            InputText = "jks",
            SourceProfileId = KrutiDev010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        AssertEqual("KrutiDev010 'jks' -> Unicode 'रो'", "रो", kdRo.OutputText);

        var uniToKdRo = engine.Convert(new ConversionRequest
        {
            InputText = "रो",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        AssertEqual("Unicode 'रो' -> KrutiDev010 'jks'", "jks", uniToKdRo.OutputText);

        var uniToSdRo = engine.Convert(new ConversionRequest
        {
            InputText = "रो",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = ShreeDev0714Profile.ProfileId
        });
        AssertEqual("Unicode 'रो' -> ShreeDev0714 'amo'", "amo", uniToSdRo.OutputText);
        AssertEqual("ShreeDev0714 'amo' -> Unicode 'रो'", "रो", engine.Convert(new ConversionRequest
        {
            InputText = "amo",
            SourceProfileId = ShreeDev0714Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        var uniToSlRo = engine.Convert(new ConversionRequest
        {
            InputText = "रो",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = ShreeLipiProfile.ProfileId
        });
        AssertEqual("Unicode 'रो' -> ShreeLipi 'am{'", "am{", uniToSlRo.OutputText);
        AssertEqual("ShreeLipi 'am{' -> Unicode 'रो'", "रो", engine.Convert(new ConversionRequest
        {
            InputText = "am{",
            SourceProfileId = ShreeLipiProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        // Verified TTF glyph fixes for KrutiDev 010 & DevLys 010: £=ख्र, ð=ठ्ठ, ö/˜=द्भ, ó=स्त्र, ù=द्म, Üo=श्व, Üz=श्र्, ¢=े, õ=र्ैं
        var kdSpecial = "ख्र ठ्ठ द्भ स्त्र द्म श्व ठ्र कार्तिक विश्व धर्म कार्य।";
        var kdSpecialEnc = engine.Convert(new ConversionRequest
        {
            InputText = kdSpecial,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = KrutiDev010Profile.ProfileId
        });
        AssertEqual("Round-trip TTF-verified KrutiDev010 specials", kdSpecial, engine.Convert(new ConversionRequest
        {
            InputText = kdSpecialEnc.OutputText,
            SourceProfileId = KrutiDev010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);
        AssertEqual("KrutiDev010 decode '£ ð ö ó ù Üo d¢ f' -> Unicode", "ख्र ठ्ठ द्भ स्त्र द्म श्व के ि", engine.Convert(new ConversionRequest
        {
            InputText = "£ ð ö ó ù Üo d¢ f",
            SourceProfileId = KrutiDev010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText.TrimEnd(' ') is var decSpec ? decSpec : string.Empty);

        // Verified ShreeDev0714 stem joiners (H$, Q>, ho>, etc.) and rakar conjuncts (ट्रक छ्र ड्र ढ्र); ०..९ encode cleanly to ASCII 0..9 and decode preserving 0..9
        var sdExtended = "के ङे छे टे ठे डे ढे ळे हे ऊँ प्त ख्र स्त्र ट्रक ड्रम छ्र ढ्र भारत २०२६।";
        var uniToSdExt = engine.Convert(new ConversionRequest
        {
            InputText = sdExtended,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = ShreeDev0714Profile.ProfileId
        });
        if (!uniToSdExt.OutputText.Contains("Ho$") || !uniToSdExt.OutputText.Contains("Q—>") || !uniToSdExt.OutputText.Contains("2026"))
            throw new InvalidOperationException($"ShreeDev0714 should encode 'के' as 'Ho$', 'ट्र' as 'Q—>', and '२०२६' as '2026', got '{uniToSdExt.OutputText}'.");
        AssertEqual("Round-trip ShreeDev0714 extended joiners & rakars", "के ङे छे टे ठे डे ढे ळे हे ऊँ प्त ख्र स्त्र ट्रक ड्रम छ्र ढ्र भारत 2026।", engine.Convert(new ConversionRequest
        {
            InputText = uniToSdExt.OutputText,
            SourceProfileId = ShreeDev0714Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        // Verified ShreeLipi extended joiners, rakars, and chart Alt-codes (हृदय, घ्, झ्, द्न, ठ्ठ, य्, ्य, ङ, ळ, ॐ, ऽ)
        var slExtended = "किताब के क्षेत्रों में हृदय ट्रकों की पढ़ाई विश्वास ॐ ऽ २०२६।";
        var uniToSlExt = engine.Convert(new ConversionRequest
        {
            InputText = slExtended,
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = ShreeLipiProfile.ProfileId
        });
        if (!uniToSlExt.OutputText.Contains("öX"))
            throw new InvalidOperationException($"ShreeLipi should encode 'हृद' as 'öX' per Alt0246 chart, got '{uniToSlExt.OutputText}'.");
        AssertEqual("Round-trip ShreeLipi extended chart mappings", "किताब के क्षेत्रों में हृदय ट्रकों की पढ़ाई विश्वास ॐ ऽ 2026।", engine.Convert(new ConversionRequest
        {
            InputText = uniToSlExt.OutputText,
            SourceProfileId = ShreeLipiProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        AssertEqual("ShreeLipi Alt-code decode (¿ Â Ö Ç æ ç ö › @)", "घ् झ् द्न ठ्ठ य् ्य हृ ॐ ऽ", engine.Convert(new ConversionRequest
        {
            InputText = "¿ Â Ö Ç æ ç ö › @",
            SourceProfileId = ShreeLipiProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        AssertEqual("KrutiDev/DevLys Ÿ -> त्त् decode", "त्त्", engine.Convert(new ConversionRequest
        {
            InputText = "Ÿ",
            SourceProfileId = DevLys010Profile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        // 50 tricky words round-trip stress test across all 4 legacy encodings
        var trickyWords = new[]
        {
            "रो", "रोशन", "स्थिति", "व्यक्ति", "प्रिंट", "निश्चित", "पृथ्वी", "मूर्ति", "शक्ति", "बुद्धि",
            "द्वितीय", "विद्यालय", "सूर्य", "कार्तिक", "धर्म", "आशीर्वाद", "पर्वत", "अर्चना", "मूर्ख", "शीर्षक",
            "निर्माण", "क्योंकि", "श्री", "श्रीमान", "राष्ट्र", "राष्ट्रीय", "ट्रक", "क्षत्रिय", "विज्ञान", "प्रसिद्ध",
            "क्रांति", "ज़िंदगी", "फ़ैसला", "ख़बर", "क़ानून", "पढ़ाई", "लड़का", "अँधेरा", "हँसी", "प्राप्त",
            "भक्त", "उत्तर", "हृदय", "गृह", "स्रोत", "विश्वास", "प्रार्थना", "कोरलमेट", "अंतर्राष्ट्रीय", "महत्त्वपूर्ण"
        };
        foreach (var pid in new[] { KrutiDev010Profile.ProfileId, DevLys010Profile.ProfileId, ShreeDev0714Profile.ProfileId, ShreeLipiProfile.ProfileId })
        {
            foreach (var word in trickyWords)
            {
                var enc = engine.Convert(new ConversionRequest
                {
                    InputText = word,
                    SourceProfileId = UnicodeDevanagariProfile.ProfileId,
                    DestinationProfileId = pid
                });
                var dec = engine.Convert(new ConversionRequest
                {
                    InputText = enc.OutputText,
                    SourceProfileId = pid,
                    DestinationProfileId = UnicodeDevanagariProfile.ProfileId
                });
                AssertEqual($"50-word round-trip [{pid}] {word}", word, dec.OutputText);
            }
        }

        // 6. Verify Standalone PUA Safety Guard on an Isolated Test Registry
        var puaEngine = new ConversionEngine(safetyRegistry);
        var puaBlocked = puaEngine.Convert(new ConversionRequest
        {
            InputText = "\uF064\uF06B",
            SourceProfileId = "test_pua_unsupported",
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        });
        if (puaBlocked.Success || !puaBlocked.Report.HasError)
            throw new InvalidOperationException("Unverified Symbol PUA profile must refuse silent conversion.");

        // 7. Auto-Detection & Ambiguity Protection across the 5 Core Systems
        var detUni = engine.Detector.Detect("हिंदी पाठ रूपांतरण");
        if (detUni.RecommendedProfileId != UnicodeDevanagariProfile.ProfileId || detUni.IsAmbiguous)
            throw new InvalidOperationException("AutoDetector failed to identify clear Unicode Devanagari.");

        var detArialUni = engine.Detector.Detect("रो", "Arial");
        if (detArialUni.RecommendedProfileId != UnicodeDevanagariProfile.ProfileId)
            throw new InvalidOperationException("AutoDetector must recognize Unicode Hindi even when Corel font reports 'Arial'.");

        var detByFont = engine.Detector.Detect("Hkkjr", "DevLys 010");
        if (detByFont.RecommendedProfileId != DevLys010Profile.ProfileId || detByFont.IsAmbiguous)
            throw new InvalidOperationException("AutoDetector failed to match explicit DevLys 010 font hint.");

        var detAmbiguous = engine.Detector.Detect("jks", "Arial");
        if (!detAmbiguous.IsAmbiguous || detAmbiguous.RecommendedProfileId != KrutiDev010Profile.ProfileId)
            throw new InvalidOperationException("AutoDetector must pick Kruti Dev 010 as top match while flagging KrutiDev/DevLys ambiguity for 'jks'.");

        var detShreeDev = engine.Detector.Detect("amo", null);
        if (detShreeDev.RecommendedProfileId != ShreeDev0714Profile.ProfileId)
            throw new InvalidOperationException($"AutoDetector should recommend Shree Dev 0714 for 'amo', got {detShreeDev.RecommendedProfileId}.");

        var detShreeLipi = engine.Detector.Detect("am{", null);
        if (detShreeLipi.RecommendedProfileId != ShreeLipiProfile.ProfileId)
            throw new InvalidOperationException($"AutoDetector should recommend Shree Lipi for 'am{{', got {detShreeLipi.RecommendedProfileId}.");

        // Uncertain auto-detect blocks unsafe blind apply unless AllowUncertainAutoDetect = true (preview)
        var guardedAuto = engine.Convert(new ConversionRequest
        {
            InputText = "fdrkc fganh",
            SourceProfileId = "auto",
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId,
            AllowUncertainAutoDetect = false
        });
        if (guardedAuto.Success)
            throw new InvalidOperationException("Engine must block uncertain auto-detection when AllowUncertainAutoDetect is false.");

        var previewAuto = engine.Convert(new ConversionRequest
        {
            InputText = "jks",
            SourceProfileId = "auto",
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId,
            AllowUncertainAutoDetect = true
        });
        AssertEqual("Auto-detect preview 'jks' -> 'रो'", "रो", previewAuto.OutputText);

        // 8. Multi-Paragraph & Mixed-Content Preservation + Colon Ambiguity Guard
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

        // 9. Font Map Meaning Preservation ("रोशन डामोर") + Bidirectional English <-> Hindi Transliteration Mode
        var roshanUnicode = "रोशन डामोर";
        foreach (var profileId in new[]
        {
            DevLys010Profile.ProfileId,
            KrutiDev010Profile.ProfileId,
            ShreeDev0714Profile.ProfileId,
            ShreeLipiProfile.ProfileId
        })
        {
            var encoded = engine.Convert(new ConversionRequest
            {
                InputText = roshanUnicode,
                SourceProfileId = UnicodeDevanagariProfile.ProfileId,
                DestinationProfileId = profileId
            });
            var decoded = engine.Convert(new ConversionRequest
            {
                InputText = encoded.OutputText,
                SourceProfileId = profileId,
                DestinationProfileId = UnicodeDevanagariProfile.ProfileId
            });
            AssertEqual($"Roshan Damor roundtrip via {profileId}", roshanUnicode, decoded.OutputText);
        }

        var bilingualEngine = new ConversionEngine(EncodingRegistry.CreateWithEnglishPhonetic());

        // AutoDetector in bilingual registry must STILL never hijack Arial Remington input ('jks') as English!
        var detBilingualArial = bilingualEngine.Detector.Detect("jks", "Arial");
        if (detBilingualArial.RecommendedProfileId == EnglishPhoneticProfile.ProfileId)
            throw new InvalidOperationException("AutoDetector must not falsely classify legacy Remington text as English when font hint is Arial.");

        // 10. Abbasi* Remington Legacy Font Matching -> Unicode <-> DevLys 010
        var abbasiProfile = registry.FindByFontName("Abbasi Yamini");
        if (abbasiProfile == null || abbasiProfile.Id != DevLys010Profile.ProfileId)
            throw new InvalidOperationException("Expected 'Abbasi Yamini' to resolve to DevLys 010 profile.");
        var abbasiConv = engine.Convert(new ConversionRequest
        {
            InputText = "सलौनी जैन",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = abbasiProfile.Id
        });
        AssertEqual("Unicode -> Abbasi/DevLys 'सलौनी जैन'", "lykSuh tSu", abbasiConv.OutputText);

        // English -> Unicode Hindi (Title Case, Lexicon, Clusters, Sanscript/ITRANS)
        AssertEqual("English 'roshan damor' -> Unicode", "रोशन डामोर", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "roshan damor",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        AssertEqual("English Title Case 'Roshan Damor' -> Unicode", "रोशन डामोर", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "Roshan Damor",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        AssertEqual("English Title Case 'Anil Patel' -> Unicode", "अनिल पटेल", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "Anil Patel",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        AssertEqual("English 'priya sharma' -> Unicode", "प्रिया शर्मा", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "priya sharma",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        // English -> Unicode -> Legacy Font Map chaining
        var engToDevLys = bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "roshan damor",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = DevLys010Profile.ProfileId
        });
        AssertEqual("English 'roshan damor' -> DevLys010 'jks'ku Mkeksj'", "jks'ku Mkeksj", engToDevLys.OutputText);

        // Hindi (Unicode & Legacy) -> English Romanization with Hindi schwa deletion
        AssertEqual("Unicode 'रोशन डामोर' -> English 'roshan damor'", "roshan damor", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "रोशन डामोर",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = EnglishPhoneticProfile.ProfileId
        }).OutputText);

        AssertEqual("Unicode 'नमस्ते भारत सरकार प्रकाश कमल' -> English", "namaste bharat sarkar prakash kamal", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "नमस्ते भारत सरकार प्रकाश कमल",
            SourceProfileId = UnicodeDevanagariProfile.ProfileId,
            DestinationProfileId = EnglishPhoneticProfile.ProfileId
        }).OutputText);

        AssertEqual("DevLys010 'jks'ku Mkeksj' -> English 'roshan damor'", "roshan damor", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "jks'ku Mkeksj",
            SourceProfileId = DevLys010Profile.ProfileId,
            DestinationProfileId = EnglishPhoneticProfile.ProfileId
        }).OutputText);

        // 10. Real-world Hinglish Phonetic Fixes & Google Input Tools-Style Multi-Candidate Suggestions
        var realWordChecks = new (string Input, string ExpectedUnicode)[]
        {
            ("harish", "हरीश"),
            ("sarita", "सरिता"),
            ("mamta", "ममता"),
            ("ganpati", "गणपति"),
            ("kavita", "कविता"),
            ("desai", "देसाई"),
            ("raju", "राजू"),
            ("devi", "देवी"),
            ("patidar", "पाटीदार")
        };
        foreach (var (inp, exp) in realWordChecks)
        {
            var r = bilingualEngine.Convert(new ConversionRequest
            {
                InputText = inp,
                SourceProfileId = EnglishPhoneticProfile.ProfileId,
                DestinationProfileId = UnicodeDevanagariProfile.ProfileId
            });
            AssertEqual($"Hinglish word '{inp}'", exp, r.OutputText);
        }

        // Unfamiliar Hinglish ending -a / -i / -u rule test (not in lexicon)
        AssertEqual("Rule-based -a ending 'rashmika'", "रश्मिका", bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "rashmika",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = UnicodeDevanagariProfile.ProfileId
        }).OutputText);

        var damorCandidates = EnglishPhoneticProfile.GetCandidatesForWord("damor");
        if (damorCandidates.Count < 3 || !damorCandidates.Contains("डामोर") || !damorCandidates.Contains("दमोर"))
            throw new InvalidOperationException($"Expected multiple ranked suggestions for 'damor', got: {string.Join(", ", damorCandidates)}");

        var hindiVariants = EnglishPhoneticProfile.GetUnicodeWordVariants("हिंदी");
        if (!hindiVariants.Contains("हिन्दी"))
            throw new InvalidOperationException($"Expected 'हिन्दी' variant for 'हिंदी', got: {string.Join(", ", hindiVariants)}");

        // WordOverride propagation through Unicode -> DevLys 010
        var overriddenDevLys = bilingualEngine.Convert(new ConversionRequest
        {
            InputText = "roshan damor",
            SourceProfileId = EnglishPhoneticProfile.ProfileId,
            DestinationProfileId = DevLys010Profile.ProfileId,
            WordOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["damor"] = "दामोर"
            }
        });
        AssertEqual("WordOverride 'damor'->'दामोर' chained into DevLys010", "jks'ku nkeksgj".Replace("sgj", "sj"), overriddenDevLys.OutputText);

        Console.WriteLine($"All Universal Hindi Converter 5-profile + Bidirectional + Suggestion tests passed ({HindiTestVectors.All.Count} vectors + verified TTF glyph fixes + ShreeDev/ShreeLipi + bilingual + multi-candidate selection).");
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
