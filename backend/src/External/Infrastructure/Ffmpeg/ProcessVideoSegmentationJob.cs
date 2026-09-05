using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Infrastructure.Data;
using Infrastructure.Services;
using Quartz;

namespace Infrastructure.Ffmpeg
{

    [DisallowConcurrentExecution]
    public class ProcessVideoSegmentationJob(
        VideoProcessor videoProcessor,
        AppDbContext appDbContext
    ) : IJob
    {
        public async Task Execute(IJobExecutionContext context)
        {
            var video = await appDbContext
                .Videos
                .Where(x => x.Processed == false)
                .OrderBy(x => x.CreatedAtUtc)
                .FirstOrDefaultAsync() ?? throw new NotFoundException("Video.NotFound");

            await videoProcessor.ProcessAsync(video.Id);
        }
    }
}