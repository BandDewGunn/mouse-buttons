const keyLegends = {
  "`": { shift: "~", alt: "Ё" },
  "1": { shift: "!" },
  "2": { shift: "@", alt: "\"" },
  "3": { shift: "#", alt: "№" },
  "4": { shift: "$", alt: ";" },
  "5": { shift: "%" },
  "6": { shift: "^", alt: ":" },
  "7": { shift: "&", alt: "?" },
  "8": { shift: "*" },
  "9": { shift: "(" },
  "0": { shift: ")" },
  "-": { shift: "_" },
  "=": { shift: "+" },
  "Q": { alt: "Й" },
  "W": { alt: "Ц" },
  "E": { alt: "У" },
  "R": { alt: "К" },
  "T": { alt: "Е" },
  "Y": { alt: "Н" },
  "U": { alt: "Г" },
  "I": { alt: "Ш" },
  "O": { alt: "Щ" },
  "P": { alt: "З" },
  "[": { shift: "{", alt: "Х" },
  "]": { shift: "}", alt: "Ъ" },
  "\\": { shift: "|", alt: "/" },
  "A": { alt: "Ф" },
  "S": { alt: "Ы" },
  "D": { alt: "В" },
  "F": { alt: "А" },
  "G": { alt: "П" },
  "H": { alt: "Р" },
  "J": { alt: "О" },
  "K": { alt: "Л" },
  "L": { alt: "Д" },
  ";": { shift: ":", alt: "Ж" },
  "'": { shift: "\"", alt: "Э" },
  "Z": { alt: "Я" },
  "X": { alt: "Ч" },
  "C": { alt: "С" },
  "V": { alt: "М" },
  "B": { alt: "И" },
  "N": { alt: "Т" },
  "M": { alt: "Ь" },
  ",": { shift: "<", alt: "Б" },
  ".": { shift: ">", alt: "Ю" },
  "/": { shift: "?", alt: "," },
};

function legendText(name) {
  const legend = keyLegends[name];
  if (!legend)
    return name;

  const symbols = [name];
  if (legend.shift)
    symbols.push(legend.shift);
  if (legend.alt)
    symbols.push(legend.alt);
  return symbols.join(", ");
}
