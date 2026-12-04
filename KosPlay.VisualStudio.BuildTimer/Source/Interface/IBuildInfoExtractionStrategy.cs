using System;
using System.Collections.Generic;

namespace KosPlay.VisualStudio.BuildTimer
{
    public interface IBuildInfoExtractionStrategy
    {
        List<ProjectBuildInfo> GetBuildProgressInfo();

        event EventHandler BuildInfoUpdated;
    }
}
