namespace LiquidVictor.Output.RevealJs.Entities;

public class BuilderOptions
{
    public bool BuildTitleSlide { get; set; } = true;

    public bool BuildIndexSlide { get; set; } = true;
    public bool BuildResourcesSlide { get; set; } = true;

    public bool MakeSoloImagesFullScreen { get; set; }
}
