namespace Assets.Source.Enum
{
    public enum CursorType
    {
        Default,
        Hover,
        Click,
        Drag,

        // Hover-only variants
        Enter,
        Text,
        Inspect,

        // Report capture mode
        Camera,

        // Hovering a placed world object that can be picked up
        Destroy,
    }
}