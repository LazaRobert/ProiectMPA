using Microsoft.AspNetCore.Mvc;
using ProiectMPA.MLApi.ML;

namespace ProiectMPA.MLApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SentimentController : ControllerBase
    {
        private readonly MLService _mlService;

        public SentimentController()
        {
            _mlService = new MLService();
        }

        [HttpPost]
        public ActionResult<string> Predict([FromBody] string reviewText)
        {
            if (string.IsNullOrEmpty(reviewText))
            {
                return BadRequest("Te rog scrie un text.");
            }

            var result = _mlService.Predict(reviewText);

            if (result.Prediction == true)
            {
                return Ok("Positive");
            }
            else
            {
                return Ok("Negative");
            }
        }
    }
}