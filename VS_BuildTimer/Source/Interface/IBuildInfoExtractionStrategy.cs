using System;
using System.Collections.Generic;

namespace VSBuildTimer
{
    public interface IBuildInfoExtractionStrategy
    {
        List<ProjectBuildInfo> GetBuildProgressInfo();

        event EventHandler BuildInfoUpdated;
    }
}
