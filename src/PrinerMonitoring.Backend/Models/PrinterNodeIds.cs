using Opc.Ua;

namespace PrinterMonitoring.Backend.Models;

public record PrinterNodeIds(
    NodeId Printer,
    NodeId Start,
    NodeId Pause,
    NodeId Resume,
    NodeId Stop,
    NodeId Reset,
    NodeId PrinterId,
    NodeId Manufacturer,
    NodeId Model,
    NodeId State,
    NodeId IsOnline,
    NodeId HasError,
    NodeId ErrorMessage,
    NodeId CurrentJob,
    NodeId Progress,
    NodeId PrintedItems,
    NodeId TargetItems,
    NodeId Temperature,
    NodeId PaperLevel,
    NodeId InkLevel
);
