using AnkiNet.CollectionFile.Model;
using AnkiNet.CollectionFile.Model.Json;
using System.Text.Json;

namespace AnkiNet.CollectionFile;

internal sealed class InternalConverter
{
    public InternalConverter()
    {
    }

    public Collection ConvertAnkiCollectionToCollection(AnkiCollection collection)
    {
        var result = new Collection(
            1, // Arbitrary
            0,
            0,
            0,
            11, // See https://github.com/ankitects/anki/blob/main/rslib/src/storage/upgrades/mod.rs (should it be 18?)
            0,
            0,
            0,
            new JsonConfiguration
            {
                SortBackwards = false,
                CurrentDeck = 1,
                DueCounts = true,
                SortType = "noteFld",
                CurrentModel = collection.NoteTypes.First().Id,
                TimeLimit = 0,
                NewSpread = 0,
                CollapseTime = 1200,
                EstimateTimes = true,
                AddToCurrent = true,
                NextPosition = 1,
                DayLearnFirst = false,
                SchedulerVersion = 2,
                CreationOffset = -480,
                ActiveDecks = new[] { 1 },
                NewBury = false,
                LastUnburied = 0,
            },
            collection.NoteTypes.ToDictionary(
                nt => nt.Id,
                nt => new JsonModel
                {
                    Id = nt.Id,
                    Name = nt.Name,
                    ModificationTime = 0,
                    Css = nt.Css ?? string.Empty,
                    DefaultDeckId = null,
                    ModelType = (int)nt.ModelType,
                    UpdateSequenceNumber = 0,
                    LegacyVersionNumber = null,
                    LatexPost = "\\end{ document }",
                    LatexPre = "\\documentclass[12pt]{article}\n\\special{papersize=3in,5in}\n\\usepackage[utf8]{inputenc}\n\\usepackage{amssymb,amsmath}\n\\pagestyle{empty}\n\\setlength{\\parindent}{0in}\n\\begin{document}\n",
                    LatexSvg = false,
                    BrowserSortField = nt.BrowserSortField,
                    LastAddedNoteTags = null,
                    CardTemplates = nt.CardTypes.Select(ct => new JsonCardTemplate
                    {
                        TemplateName = ct.Name,
                        TemplateOrdinal = ct.Ordinal,
                        DeckOverrideId = ct.DeckOverrideId,
                        AnswerFormat = ct.AnswerFormat,
                        BrowserAnswerFormat = ct.BrowserAnswerFormat,
                        QuestionFormat = ct.QuestionFormat,
                        BrowserQuestionFormat = ct.BrowserQuestionFormat,
                        BFont = ct.BrowserFont,
                        BSize = ct.BrowserSize
                    }).ToArray(),
                    Fields = nt.Fields.Select(field => new JsonField
                    {
                        FieldName = field.Name,
                        FieldNumber = field.Ordinal,
                        IsRightToLeft = field.IsRightToLeft,
                        IsSticky = field.IsSticky,
                        Font = field.Font,
                        FontSize = field.FontSize,
                        Description = field.Description ?? string.Empty,
                        Media = null
                    }).ToArray(),
                    RequiredFields = BuildRequiredFields(nt)
                }
            ),
            collection.Decks.ToDictionary(
                d => d.Id,
                d => new JsonDeck
                {
                    Id = d.Id,
                    LastModificationTime = 0,
                    Name = d.Name,
                    UpdateSequenceNumber = 0,
                    NewToday = new[] { 0, 0 },
                    ReviewedToday = new[] { 0, 0 },
                    LearnedToday = new[] { 0, 0 },
                    TimeToday = new[] { 0, 0 },
                    IsCollapsed = false,
                    IsCollapsedInBrowser = false,
                    Description = string.Empty, // TODO Handle deck description?
                    IsDynamic = 0,
                    ConfigurationGroupId = 1,
                    ExtendedNewCardLimit = 0,
                    ExtendedReviewCardLimit = 0,
                }
            ),
            new Dictionary<long, JsonDeckConfguration>
            {
                {
                    1,
                    new JsonDeckConfguration
                    {
                        Id = 1,
                        LastModificationTime = 0,
                        Name = "Default",
                        UpdateSequenceNumber = 0,
                        AutoplayQuestionAudio = true,
                        ReplayQuestionAudio = true,
                        ShowTimer = 0,
                        IsDynamic = false,
                        StopTimerAfterSeconds = 0,
                        LapseCardsConfiguration = new JsonLapseCardsConfiguration
                        {
                            Delays = new[]{ 10f },
                            LapsedIntervalMultiplierPercent = 0,
                            LeechAction = 1,
                            LeechFailsAllowedCount = 8,
                            MinimumInterfalAfterLeech = 1
                        },
                        NewCardsConfiguration = new JsonNewCardsConfiguration
                        {
                            Bury = false,
                            Delays = new[] { 1f, 10f },
                            InitialEaseFactor = 2500,
                            IntDelays = new[] { 1, 4, 0 },
                            NewCardsPerDay = 20,
                            NewCardsShowOrder = 1,
                            Separate = 0
                        },
                        ReviewCardsConfiguration = new JsonReviewCardsConfiguration
                        {
                            Bury = false,
                            CardsToReviewPerDay = 200,
                            Ease4 = 1.3f,
                            Fuzz = 0,
                            HardFactor = 1.2f,
                            IntervalMultiplicationFactor = 1,
                            MaximumReviewInterval = 36500,
                            MinSpace = 0
                        }
                    }
                }
            },
            "{}"
        );

        var allCards = collection.Decks.SelectMany(d => d.Cards).ToArray();
        var allNotes = allCards.Select(d => d.Note).Distinct().ToArray();
        var deckIdByCardId = collection.Decks
            .SelectMany(d => d.Cards.ToDictionary(c => c.Id, c => d.Id))
            .ToDictionary(d => d.Key, d => d.Value);

        result.Notes = allNotes.Select(n => new Note(
            n.Id,
            n.Guid,
            n.NoteTypeId,
            n.ModifiedDateTime,
            n.UpdateSequenceNumber,
            n.Tags,
            n.Fields,
            n.SortField,
            n.FieldChecksum,
            0,
            ""
        )).ToArray();

        result.Cards = allCards.Select(c => new Card(
            c.Id,
            c.Note.Id,
            deckIdByCardId[c.Id],
            c.CardOrdinal,
            0,
            0,
            CardLearningType.New,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            ""
        )).ToArray();

        result.RevLogs = Array.Empty<RevisionLog>();
        result.Graves = Array.Empty<Grave>();
        
        return result;
    }

    public AnkiCollection ConvertCollectionToAnkiCollection(Collection collection)
    {
        var resultCollection = new AnkiCollection();

        foreach (var model in collection.Models.Values)
        {
            var cardTypes = model.CardTemplates.Select(ct =>
            {
                return new AnkiCardType(
                    ct.TemplateName,
                    ct.TemplateOrdinal,
                    ct.QuestionFormat,
                    ct.AnswerFormat,
                    ct.DeckOverrideId,
                    ct.BrowserQuestionFormat,
                    ct.BrowserAnswerFormat,
                    ct.BFont,
                    ct.BSize
                );
            }).ToArray();

            var ankiFields = model.Fields.Select(field =>
            {
                return new AnkiField(
                    field.FieldName,
                    field.FieldNumber,
                    field.Font,
                    field.FontSize,
                    field.IsRightToLeft,
                    field.IsSticky,
                    field.Description
                );
            }).ToArray();

            var noteType = new AnkiNoteType(
                model.Id,
                model.Name,
                cardTypes,
                ankiFields,
                model.Css,
                model.ModelType == (int)AnkiNoteTypeModelType.Cloze ? AnkiNoteTypeModelType.Cloze : AnkiNoteTypeModelType.Standard,
                model.BrowserSortField,
                ParseRequiredFieldRules(model.RequiredFields)
            );
            resultCollection.AddNoteType(noteType);
        }

        // Add the decks.
        foreach (var deck in collection.Decks.Values)
        {
            if (deck.Id == 1)
            {
                // Do not add default deck as AnkiCollection already has it.
                continue;
            }
            resultCollection.AddDeck(deck.Id, deck.Name);
        }

        // Add the notes and their associated cards, keeping the existing ids.
        var cardsByNoteId = collection.Cards.ToLookup(c => c.NoteId);
        foreach (var note in collection.Notes)
        {
            var cardsForThisNote = cardsByNoteId[note.Id]; // TODO Error handling
            var deckId = cardsForThisNote.Select(c => c.DeckId).Distinct().Single(); // TODO Error handling

            var ids = cardsForThisNote.Select(c => (c.Ordinal, c.Id)).ToArray();

            resultCollection.AddNoteWithCards(
                note.Id, 
                deckId, 
                note.ModelId, 
                note.Fields, 
                ids,
                note.Guid,
                note.Tags,
                note.ModificationDateTime,
                note.UpdateSequenceNumber,
                note.SortField,
                note.FieldChecksum
            );
        }

        // Ignore RevLogs and Graves

        return resultCollection;
    }

    private static object[] BuildRequiredFields(AnkiNoteType noteType)
    {
        if (noteType.ModelType == AnkiNoteTypeModelType.Cloze)
        {
            return Array.Empty<object>();
        }

        return noteType.RequiredFieldRules
            .Select(ToRequiredFieldObject)
            .Cast<object>()
            .ToArray();
    }

    private static object[] ToRequiredFieldObject(AnkiRequiredFieldRule rule)
    {
        var condition = rule.Condition switch
        {
            AnkiRequiredFieldCondition.None => "none",
            AnkiRequiredFieldCondition.All => "all",
            _ => "any"
        };

        return new object[]
        {
            rule.CardOrdinal,
            condition,
            rule.FieldOrdinals.Cast<object>().ToArray()
        };
    }

    private static AnkiRequiredFieldRule[] ParseRequiredFieldRules(object[]? requiredFields)
    {
        if (requiredFields is null || requiredFields.Length == 0)
        {
            return Array.Empty<AnkiRequiredFieldRule>();
        }

        var result = new List<AnkiRequiredFieldRule>();
        foreach (var entry in requiredFields)
        {
            if (!TryParseRequiredRule(entry, out var rule))
            {
                continue;
            }

            result.Add(rule);
        }

        return result.ToArray();
    }

    private static bool TryParseRequiredRule(object entry, out AnkiRequiredFieldRule rule)
    {
        rule = default;

        if (!TryGetArrayElements(entry, out var elements) || elements.Count < 3)
        {
            return false;
        }

        if (!TryConvertToLong(elements[0], out var cardOrdinal))
        {
            return false;
        }

        if (!TryConvertToString(elements[1], out var conditionText))
        {
            return false;
        }

        if (!TryGetArrayElements(elements[2], out var fieldElements))
        {
            return false;
        }

        var fieldOrdinals = new List<int>();
        foreach (var fieldElement in fieldElements)
        {
            if (TryConvertToInt(fieldElement, out var fieldOrdinal))
            {
                fieldOrdinals.Add(fieldOrdinal);
            }
        }

        var condition = ParseCondition(conditionText);
        rule = new AnkiRequiredFieldRule(cardOrdinal, condition, fieldOrdinals.ToArray());

        return true;
    }

    private static AnkiRequiredFieldCondition ParseCondition(string conditionText)
    {
        if (conditionText.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return AnkiRequiredFieldCondition.None;
        }

        if (conditionText.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            return AnkiRequiredFieldCondition.All;
        }

        return AnkiRequiredFieldCondition.Any;
    }

    private static bool TryGetArrayElements(object value, out IReadOnlyList<object> elements)
    {
        if (value is object[] objectArray)
        {
            elements = objectArray;
            return true;
        }

        if (value is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Array)
        {
            elements = jsonElement.EnumerateArray().Select(item => (object)item).ToArray();
            return true;
        }

        elements = Array.Empty<object>();
        return false;
    }

    private static bool TryConvertToLong(object value, out long result)
    {
        if (value is long longValue)
        {
            result = longValue;
            return true;
        }

        if (value is int intValue)
        {
            result = intValue;
            return true;
        }

        if (value is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Number)
        {
            return jsonElement.TryGetInt64(out result);
        }

        result = 0;
        return false;
    }

    private static bool TryConvertToInt(object value, out int result)
    {
        if (value is int intValue)
        {
            result = intValue;
            return true;
        }

        if (value is long longValue)
        {
            result = checked((int)longValue);
            return true;
        }

        if (value is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Number)
        {
            return jsonElement.TryGetInt32(out result);
        }

        result = 0;
        return false;
    }

    private static bool TryConvertToString(object value, out string result)
    {
        if (value is string stringValue)
        {
            result = stringValue;
            return true;
        }

        if (value is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.String)
        {
            result = jsonElement.GetString() ?? string.Empty;
            return true;
        }

        result = string.Empty;
        return false;
    }
}