namespace PowerPlatform.Samples.Plugins.Core
{
    /// <summary>Dataverse event pipeline stages (IExecutionContext.Stage).</summary>
    public static class PipelineStage
    {
        public const int PreValidation = 10;
        public const int PreOperation = 20;
        public const int MainOperation = 30;
        public const int PostOperation = 40;
    }
}
