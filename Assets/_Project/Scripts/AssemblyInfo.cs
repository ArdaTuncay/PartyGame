using System.Runtime.CompilerServices;

// Test derlemeleri, oyun kodundaki "internal" (yalnızca bu derlemeye açık) üyeleri de deneyebilsin.
// Oyunun kendisini etkilemez.
[assembly: InternalsVisibleTo("Kaos.Tests.EditMode")]
[assembly: InternalsVisibleTo("Kaos.Tests.PlayMode")]
