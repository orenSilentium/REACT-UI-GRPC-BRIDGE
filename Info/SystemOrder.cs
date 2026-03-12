using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.IO;
using System.Text.RegularExpressions;

namespace nEnums.SystemOrderGeneric;
public partial class SystemOrder : ObservableObject
{

    public SystemOrder()
    {

    }

    public string KLM => MaxNumOfIO.MaxNumOfRefs + "x" + MaxNumOfIO.MaxNumOfP_Errs + "x" + MaxNumOfIO.MaxNumOfSpks;
    public Guid Id { get; set; } = Guid.NewGuid();
    [ObservableProperty]
    string name;
    /// <summary>
    /// the Hardware to connect.
    /// </summary>
    /// 
    [ObservableProperty]
    string configType;

    [ObservableProperty]
    string silOutType;
    [ObservableProperty]
    bool isMock;

    [ObservableProperty]
    eAmp_Type ampHW;
    [ObservableProperty]
    eTier1Type tier1;
    [ObservableProperty]
    eCustomer customer;

    [ObservableProperty] eConnectionTypeRT rTConnectionType;
    [ObservableProperty] eConnectionTypeOffline offlineConnectionType;
    /// <summary>
    /// Grpc Process IP
    /// </summary>
    [JsonIgnore]
    public string SatelliteProcessIP { get; set; } = "localhost";
    /// <summary>
    /// Grpc Process Port
    /// </summary>
    [JsonIgnore]
    public int SatelliteProcessPort { get; set; } = 42069;
    [ObservableProperty]
    int maxFreqASD = 4;
    /// <summary>
    /// EOC / Whale(Orcca) / BlockFFT
    /// </summary>
    [ObservableProperty] eAlgoType selectedAlgo;
    /// <summary>
    /// decide if padding is avaiable.
    /// </summary>
    [ObservableProperty]
    bool filterFlexability;
    /// <summary>
    /// Removeing IO only from the end
    /// </summary>
    [ObservableProperty] bool idsRemovedFromEnd;
    [ObservableProperty]
    eSampFreq sampleFreq;

    /// <summary>
    /// Is able to wrtie or read from flash
    /// </summary>
    [ObservableProperty] bool flashCapabilities  = false;
    [ObservableProperty] bool considerConnectionsWhenParsingFilters;
    [ObservableProperty] bool isQbecuBase= false;

    [ObservableProperty] SPDIF sPDIF = new();
    [ObservableProperty] SPI sPI = new();
    [ObservableProperty] UART uART = new();
    [ObservableProperty] ETH eTH = new();
    [ObservableProperty] CarModels carModels = new();

    [ObservableProperty] GeneralProps generalProps = new();

    /// <summary>
    /// Max IO For DSP , Used in Config.
    /// </summary>
    [ObservableProperty] MaxNumOfIO maxNumOfIO=new();


    public MaxNumOfIO MaxNumOfIoCarModel => CarModels.CarsModels.FirstOrDefault(x => x.Name == CarModels.CarModelSelected)?.CarModelGeneralProps ?? MaxNumOfIO;
    /// <summary>
    /// Max IO Silout Struct
    /// </summary>
    [ObservableProperty] MaxSiloutOrder maxSiloutOrder =new();
    [ObservableProperty]  FeaturesDto misc = new FeaturesDto();
    [ObservableProperty] ParametersRanges validtionRanges= new();
    public bool CheackFeature(eFeatures key)
    {
        try
        {
            var feat = Misc.Features.FirstOrDefault(x => x.Name == key);
            if (feat is null)
                return false;

            return feat.Enabled;

        }
        catch
        {
            return false;
        }
    }
    public bool MTF_SaveDebugDatFilesVisible { get; set; } = false;
   

    public void CheckMTF_SaveDebugDatFilesFeatureExists()
    {
        try
        {
            var feat = Misc.Features.FirstOrDefault(x => x.Name == eFeatures.MTF_SaveDebugDatFiles);
            if (feat is null)
                MTF_SaveDebugDatFilesVisible = false;
            else
                MTF_SaveDebugDatFilesVisible = true;

        }
        catch
        {
            MTF_SaveDebugDatFilesVisible = false;
        }
    }

    public string Title()
    {
        var algo = SelectedAlgo switch
        {
            eAlgoType.BFFT => "DUSKY",
            eAlgoType.ORCAA=> "WHALE",
            eAlgoType.ASD => "ASD"
        };
        return $"{Customer} / {Tier1} - {algo} - {Name} - ({KLM})";
    }
    public override string ToString()
    {
        return $"{Name} - {AmpHW} - {SelectedAlgo} - {(int)SampleFreq}";
    }


}

public partial class CarModels : ObservableObject
{
  
    public ObservableCollection<CarModel> CarsModels { get; set; }

    public string CarModelSelected {get;set;}
}

public partial class CarModel : ObservableValidator
{
    
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(CarModel), nameof(ValidateName))]
    string name ;
    public static ValidationResult ValidateName(string value, ValidationContext context)
    {
        if (string.IsNullOrEmpty(value))
        {
            return new ValidationResult("Name is required", new[] { nameof(Name) });
        }
        Regex containsABadCharacter = new Regex("["
          + Regex.Escape(new string(System.IO.Path.GetInvalidFileNameChars())) + "]");
        if (containsABadCharacter.IsMatch(value)) { return new ("Invalid Chars!", new[] { nameof(Name) }); }
        
        return ValidationResult.Success;
    }

    public string Description { get; set; }
    [JsonIgnore]
    public string ToolTip => Description + $" - [{CarModelGeneralProps.MaxNumOfRefs}x{CarModelGeneralProps.MaxNumOfP_Errs}x{CarModelGeneralProps.MaxNumOfSpks}x{CarModelGeneralProps.MaxNumOfV_Errs}]";
    public CarModelGeneralProps CarModelGeneralProps { get; set; } = new();



    public override string ToString()
    {
        return Name + " | " + ToolTip;
    }
}

public class SPDIF
{
    public int SpdifChannel { get; set; } = 8;
    public eSampFreq SpdifSampleFreq { get; set; } = eSampFreq.FREQ_1523;
    public eSampFreq AnalogSampleFreq { get; set; } = eSampFreq.FREQ_1523;

    public bool AnalogFromSPDIF { get; set; }
}
public class ETH
{

    /// <summary>
    /// Only valid when <see cref="RTConnectionType"/> is UDP / TCP
    /// </summary>
    public string RT_IP { get; set; }
    /// <summary>
    /// Only valid when <see cref="RTConnectionType"/> is UDP / TCP
    /// </summary>
    public string Offile_IP { get; set; }
    /// <summary>
    /// Only valid when <see cref="OfflineConnectionType"/> is UDP / TCP
    /// </summary>
    public int RT_Port { get; set; }
    /// <summary>
    /// Only valid when <see cref="OfflineConnectionType"/> is UDP / TCP
    /// </summary>
    public int Offline_Port { get; set; }
  
    public int TailSegmentSize { get; set; } = 489;
    public int SegmentSize { get; set; } = 1460;
}
public class GeneralProps
{
    [DisplayName("Number Of Mons Per Seat")]
    public int NumberOfMonitorsPerSeat { get; set; } = 2;

    [DisplayName("Number Of Speakers Per HeadRest")]
    public int NumberOfSpeakersPerHeadRest { get; set; } = 2;

    [DisplayName("Max Mips Value")]
    public double MaxMips { get; set; } = 350;

    //[DisplayName("Numder Of DPs")]
    //[Category("XML")]
    //public int NumOfDPs { get; set; } = 8;
    [DisplayName("XML Size To Erase")]
    [Category("XML")]
    public int ConfigSizeToErase { get; set; } = 2400;

    [DisplayName("Max Config Size")]
    [Category("Config")]
    public int MaxConfigSize { get; set; } = 15360;
    [DisplayName("Max Config Size EOC")]
    [Category("Config")]
    public int MaxConfigSizeEoc { get; set; } = 14000;

    [Category("Section Signatures")]
    [DisplayName("Main Signature (Before Map)")]
    public ushort MainCounter { get; set; }
    [Category("Section Signatures")]
    [DisplayName("Config Signature (After Map)")]
    public ushort ConfigCounter { get; set; }
    [Category("Section Signatures")]
    [DisplayName("EOL Signature")]
    public ushort EOLCounter { get; set; }
    [Category("Section Signatures")]
    [DisplayName("Sweep Signature")]
    public ushort SweepCounter { get; set; }
    [Category("Section Signatures")]
    [DisplayName("DP Signature")]
    public ushort DPCounter { get; set; }
    [Category("Wirte Offsets")]
    [DisplayName("XML")]
    public uint XmlWriteOffest { get; set; } = 0x210_000;
    [Category("Wirte Offsets")]
    [DisplayName("Host Config")]
    public uint HostConfigOffest { get; set; } = 0x5D0000;
    [Category("Wirte Offsets")]
    [DisplayName("Number of Adaptive Params For Dummy DP")]
    [Description("Number of int. this number *4, without the signature(int")]
    public int BFFT_AdaptiveSectionLength { get; set; } = 158;

    [Category("Config Offests")]
    [DisplayName("Map Size")]
    public uint MapSize { get; set; } = 0x5c;

    [Category("Config Offests")]
    [DisplayName("TT In Control Offset")]
    public uint TtInControlOffest { get; set; } = 8;

    [Category("Config Offests")]
    [DisplayName("Task Offset")]
    public uint TaskOffest { get; set; } = 12;

}
public class FeaturesDto
{
    public FeaturesDto() { }


    public ObservableCollection<Tabs> TabsSelection { get; set; } = new ObservableCollection<Tabs>();
    public ObservableCollection<Feature> Features { get; set; } = new ObservableCollection<Feature>();
    public eOfflineInstace Instance { get; set; } = new eOfflineInstace();

}
public class Feature
{
    public Feature() { }
    public Feature(eFeatures nane, bool enabled)
    {
        Name = nane;
        Enabled = enabled;
    }
    public eFeatures Name { get; set; }
    public bool Enabled { get; set; }
}
public class Tabs
{
    public Tabs() { }

    public eTabsNames Name { get; set; }
    public eTabVisability Enabled { get; set; }
}
public class SPI
{
    public int SPI_IntrvalMS { get; set; }
    public int NumberOfSilouts { get; set; } = 3;
    [Description("Without Header (16)")]
    public int OfflineMsgLength { get; set; } = 500;

    public int OfflineMsgLengthWithHeader => OfflineMsgLength + 16;
}
public class UART
{
    /// <summary>
    /// Supported UART Baudrates
    /// </summary>
    public int UartBaudRate { get; set; } = 115200;
}

public class MaxNumOfIO
{
    [DisplayName("Max Speakers")]
    [Description("Sum of all Speakers")]
    [Category("Speakers")]
    public int MaxNumOfSpks => MaxNumOfHRsSpks + MaxNumOfDoorsSpks + MaxNumOfSubSpks + MaxNumOfCenterSpks + MaxNumOfMidSpks;

    [DisplayName("Door Spks")]
    [Category("Speakers")]
    public int MaxNumOfDoorsSpks { get; set; }

    [DisplayName("HeadRest Spks")]
    [Category("Speakers")]
    public int MaxNumOfHRsSpks { get; set; }

    [DisplayName("Sub Spks")]
    [Category("Speakers")]
    public int MaxNumOfSubSpks { get; set; }

    [DisplayName("Center Spks")]
    [Category("Speakers")]
    public int MaxNumOfCenterSpks { get; set; } = 0;

    [DisplayName("Mid Spks")]
    [Category("Speakers")]
    public int MaxNumOfMidSpks { get; set; }


    [DisplayName("Refs")]
    public int MaxNumOfRefs { get; set; }
    [DisplayName("ICMs")]
    public int ICMs { get; set; } = 0;
    [DisplayName("Sun Roof Monitors Mics")]
    public int NumOfSunRoofMonitorsMics { get; set; } = 4;
    [DisplayName("Monitors")]
    public int MaxNumOfP_Errs { get; set; }
    [DisplayName("Virtual Errors")]
    public int MaxNumOfV_Errs { get; set; }
    [DisplayName("Refs Fake")]
    [Description("Use Only for ASD")]
    public int MaxNumOfRefsFake { get; set; }
}

public class CarModelGeneralProps : MaxNumOfIO
{
    [DisplayName("Numder Of DPs")]
    [Category("GeneralProps")]
    public int NumOfDPs { get; set; } = 8;

    
    [Category("Draco")]
    public byte VehicleProject { get; set; } = 0x17;
    [Category("Draco")]
    public byte DamperType { get; set; } = 1;
    [Category("Draco")]
    public byte SpringType { get; set; } = 2;
    [Category("Draco")]
    public byte SeatNumber { get; set; } = 1;
    [Category("Draco")]
    public byte VehicleGeneration { get; set; } = 3;
    [Category("Draco")]
    public byte TwondRowConsole { get; set; } = 1;
    [Category("Draco")]
    public byte ActiveNoiseCancellation { get; set; } = 1;
    [Category("Draco")]
    public byte HeadrestSpeaker { get; set; } = 2;
}


public class MaxSiloutOrder
{
    public int SilOutSizeInBytes { get; set; } = 43;
    [DisplayName("Counter end-Offset")]
    public int CounterOffsetFromTheEnd { get; set; }
    /// <summary>
    /// Accelometrs 
    /// </summary>
    /// 
    [DisplayName("Refs")]
    public int SignalsDownload_MaxNumOfRefs { get; set; }
    [DisplayName("Spks")]
    public int SignalsDownload_MaxNumOfSpks { get; set; }
    /// <summary>
    /// Monitors
    /// </summary>
    [DisplayName("Monitors")]
    public int SignalsDownload_MaxNumOfP_Errs { get; set; }
    /// <summary>
    /// Cmic / calibrated / virtual
    /// </summary>
    [DisplayName("Virtual Errors")]
    public int SignalsDownload_MaxNumOfV_Errs { get; set; }

}
