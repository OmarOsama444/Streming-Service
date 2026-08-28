using Microsoft.AspNetCore.Mvc;
using Persistence.Services;

namespace Api.Controllers.v1
{
    [ApiController]
    [Route("api/[controller]")]
    public class VideoController(
        VideoService videoService,
        VideoProcessor videoProcessor) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult> UploadVideo(IFormFile file, CancellationToken cancellationToken)
        {
            var video = await videoService.UploadVideo(file, cancellationToken);
            return Ok(video);
        }

        [HttpPost("process/{id}")]
        public async Task<ActionResult> Process([FromRoute] Guid id)
        {
            await videoProcessor.ProcessAsync(id);
            return NoContent();
        }
    }
}