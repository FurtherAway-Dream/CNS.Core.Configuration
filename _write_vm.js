using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using System.Windows.Input;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Demo.Models.Recipe;
using CNS.Core.Configuration.Demo.ViewModels.Items;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Configuration.Serialization;
using ReactiveUI;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Recipe 配置页面 ViewModel — RecipeLibrary 全生命周期
/// </summary>
public class RecipeConfigViewModel : ReactiveObject
{
    private readonly RecipeLibrary _recipeLibrary;
    private readonly ConfigureSerializer _serializer;
    private readonly InspectionAlgorithmConfig _inspectionAlgorithm;
    private readonly CameraCaptureSettings _cameraCapture;
    private readonly DefectClassificationConfig _defectClassification;
    private readonly ConfigurationPathOptions _pathOptions;

