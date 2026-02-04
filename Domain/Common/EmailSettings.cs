using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Common
{
    public class EmailSettings
    {
        public required string SmtpServer { get; set; }
        public required int SmtpPort { get; set; }
        public required string SmtpUsername { get; set; }
        public required string SmtpPassword { get; set; }
        public required string SenderName { get; set; }
        public required string SenderEmail { get; set; }
    }
}
