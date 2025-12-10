using Microsoft.ML;
using System.Collections.Generic;
using System.Linq;

namespace ProiectMPA.MLApi.ML
{
    public class MLService
    {
        private static MLContext _mlContext;
        private static ITransformer _model;
        private static PredictionEngine<ModelInput, ModelOutput> _predictionEngine;

        static MLService()
        {
            _mlContext = new MLContext();

            var data = new List<ModelInput>
            {
                new ModelInput { SentimentText = "This movie is great and exciting", Sentiment = true },
                new ModelInput { SentimentText = "I loved every minute of it", Sentiment = true },
                new ModelInput { SentimentText = "Best movie ever seen", Sentiment = true },
                new ModelInput { SentimentText = "The actor was amazing", Sentiment = true },
                new ModelInput { SentimentText = "Very good plot and acting", Sentiment = true },
                new ModelInput { SentimentText = "Excellent performance", Sentiment = true },

                new ModelInput { SentimentText = "This movie is terrible and boring", Sentiment = false },
                new ModelInput { SentimentText = "I hated it, waste of time", Sentiment = false },
                new ModelInput { SentimentText = "Worst movie ever", Sentiment = false },
                new ModelInput { SentimentText = "The acting was bad", Sentiment = false },
                new ModelInput { SentimentText = "Very slow and stupid", Sentiment = false },
                new ModelInput { SentimentText = "Awful direction", Sentiment = false }
            };

            IDataView trainingData = _mlContext.Data.LoadFromEnumerable(data);

            var pipeline = _mlContext.Transforms.Text.FeaturizeText(outputColumnName: "Features", inputColumnName: nameof(ModelInput.SentimentText))
                .Append(_mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(labelColumnName: "Sentiment", featureColumnName: "Features"));

            _model = pipeline.Fit(trainingData);

            _predictionEngine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(_model);
        }

        public ModelOutput Predict(string text)
        {
            var input = new ModelInput { SentimentText = text };
            return _predictionEngine.Predict(input);
        }
    }
}