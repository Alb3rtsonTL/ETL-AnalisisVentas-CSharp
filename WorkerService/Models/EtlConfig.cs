using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkerService.Models;

public class EtlConfig
{
    public string CustomersCsv { get; set; } = "";
    public string ProductsCsv { get; set; } = "";
    public string OrdersCsv { get; set; } = "";
    public string OrderDetailsCsv { get; set; } = "";
    public string ConnectionString { get; set; } = "";
}
