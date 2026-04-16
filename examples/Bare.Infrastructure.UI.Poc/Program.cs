using Bare.Infrastructure.UI;
using Bare.Primitive.UI;

var output = new ConsoleUiOutput();
var input = new ConsoleUiInput();
var menu = new SelectionMenu();

var selected = menu.ReadSelection(
    output,
    input,
    "Bare.Infrastructure.UI POC",
    ["Option A", "Option B", "Option C"]);

output.WriteAt(0, Math.Max(0, output.Height - 1), $"Selected index: {selected}");
