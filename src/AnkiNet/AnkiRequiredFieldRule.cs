namespace AnkiNet;

/// <summary>
/// Defines required-field logic for one card template ordinal in a standard model.
/// </summary>
public readonly record struct AnkiRequiredFieldRule(long CardOrdinal, AnkiRequiredFieldCondition Condition, int[] FieldOrdinals);