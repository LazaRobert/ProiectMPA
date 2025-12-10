using Microsoft.ML.Data;

namespace ProiectMPA.MLApi.ML
{
    public class ModelInput
    {
        [LoadColumn(0)]
        public string SentimentText { get; set; } // Textul comentariului

        [LoadColumn(1)]
        public bool Sentiment { get; set; } // eticheta: true (Pozitiv) sau false (Negativ) - folosita la antrenare
    }

    public class ModelOutput
    {
        [ColumnName("PredictedLabel")]
        public bool Prediction { get; set; } 

        public float Probability { get; set; } 
        public float Score { get; set; }
    }
}