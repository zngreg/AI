using ForexAIAutomation.Core.Requests;
using ForexAIAutomation.Core.Results;

namespace ForexAIAutomation.Core.Interfaces;

public interface IModelTrainer
{
    Task<ModelTrainingResult> TrainAsync(ModelTrainingRequest request, CancellationToken cancellationToken);
}
