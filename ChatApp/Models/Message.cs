using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace YourProject.Models
{
    public class Message
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string SenderUserId { get; set; }

        [ForeignKey(nameof(SenderUserId))]
        public User Sender { get; set; }

        [Required]
        public string ReceiverUserId { get; set; }

        [ForeignKey(nameof(ReceiverUserId))]
        public User Receiver { get; set; }

        [Required]
        public string MessageText { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
