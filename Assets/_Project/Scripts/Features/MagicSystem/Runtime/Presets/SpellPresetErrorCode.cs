namespace Game.Features.MagicSystem.Presets
{
    public enum SpellPresetErrorCode
    {
        None,
        NullRune,
        TooFewRunes,
        TooManyRunes,
        MissingForm,
        MultipleForms,
        MissingElement,
        MultipleElements,
        TooManyModifiersAndAmplifiers,
        DuplicateRune,
        AmplifierDuplicateLimitExceeded
    }
}
