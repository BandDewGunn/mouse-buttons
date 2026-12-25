const keyLegends = {
  "`": { shift: "~", alt: "Ё", ru: "Ё", ruShift: "Ё" },
  "1": { shift: "!", ru: "1", ruShift: "!" },
  "2": { shift: "@", alt: "\"", ru: "2", ruShift: "\"" },
  "3": { shift: "#", alt: "№", ru: "3", ruShift: "№" },
  "4": { shift: "$", alt: ";", ru: "4", ruShift: ";" },
  "5": { shift: "%", ru: "5", ruShift: "%" },
  "6": { shift: "^", alt: ":", ru: "6", ruShift: ":" },
  "7": { shift: "&", alt: "?", ru: "7", ruShift: "?" },
  "8": { shift: "*", ru: "8", ruShift: "*" },
  "9": { shift: "(", ru: "9", ruShift: "(" },
  "0": { shift: ")", ru: "0", ruShift: ")" },
  "-": { shift: "_", ru: "-", ruShift: "_" },
  "=": { shift: "+", ru: "=", ruShift: "+" },
  "Q": { alt: "Й", ru: "Й", ruShift: "Й" },
  "W": { alt: "Ц", ru: "Ц", ruShift: "Ц" },
  "E": { alt: "У", ru: "У", ruShift: "У" },
  "R": { alt: "К", ru: "К", ruShift: "К" },
  "T": { alt: "Е", ru: "Е", ruShift: "Е" },
  "Y": { alt: "Н", ru: "Н", ruShift: "Н" },
  "U": { alt: "Г", ru: "Г", ruShift: "Г" },
  "I": { alt: "Ш", ru: "Ш", ruShift: "Ш" },
  "O": { alt: "Щ", ru: "Щ", ruShift: "Щ" },
  "P": { alt: "З", ru: "З", ruShift: "З" },
  "[": { shift: "{", alt: "Х", ru: "Х", ruShift: "Х" },
  "]": { shift: "}", alt: "Ъ", ru: "Ъ", ruShift: "Ъ" },
  "\\": { shift: "|", alt: "/", ru: "\\", ruShift: "/" },
  "A": { alt: "Ф", ru: "Ф", ruShift: "Ф" },
  "S": { alt: "Ы", ru: "Ы", ruShift: "Ы" },
  "D": { alt: "В", ru: "В", ruShift: "В" },
  "F": { alt: "А", ru: "А", ruShift: "А" },
  "G": { alt: "П", ru: "П", ruShift: "П" },
  "H": { alt: "Р", ru: "Р", ruShift: "Р" },
  "J": { alt: "О", ru: "О", ruShift: "О" },
  "K": { alt: "Л", ru: "Л", ruShift: "Л" },
  "L": { alt: "Д", ru: "Д", ruShift: "Д" },
  ";": { shift: ":", alt: "Ж", ru: "Ж", ruShift: "Ж" },
  "'": { shift: "\"", alt: "Э", ru: "Э", ruShift: "Э" },
  "Z": { alt: "Я", ru: "Я", ruShift: "Я" },
  "X": { alt: "Ч", ru: "Ч", ruShift: "Ч" },
  "C": { alt: "С", ru: "С", ruShift: "С" },
  "V": { alt: "М", ru: "М", ruShift: "М" },
  "B": { alt: "И", ru: "И", ruShift: "И" },
  "N": { alt: "Т", ru: "Т", ruShift: "Т" },
  "M": { alt: "Ь", ru: "Ь", ruShift: "Ь" },
  ",": { shift: "<", alt: "Б", ru: "Б", ruShift: "Б" },
  ".": { shift: ">", alt: "Ю", ru: "Ю", ruShift: "Ю" },
  "/": { shift: "?", alt: ",", ru: ".", ruShift: "," },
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

function captionRows(name) {
  const legend = keyLegends[name];
  if (!legend)
    return null;

  const items = [];
  addCaptionItem(items, legend.ru, false, "RU");
  addCaptionItem(items, name, false, "EN");
  if (legend.ruShift && legend.ruShift !== legend.ru)
    addCaptionItem(items, legend.ruShift, true, "RU");
  if (legend.shift && legend.shift !== name)
    addCaptionItem(items, legend.shift, true, "EN");

  const rows = [];
  for (const item of items) {
    const existing = rows.find((row) => row.value === item.value && row.shift === item.shift);
    if (existing) {
      if (!existing.langs.includes(item.lang))
        existing.langs.push(item.lang);
    } else {
      rows.push({ value: item.value, shift: item.shift, langs: [item.lang] });
    }
  }

  for (const row of rows) {
    if (row.langs.includes("RU") && row.langs.includes("EN"))
      row.langs = [];
  }

  return rows.length > 1 ? rows : null;
}

function addCaptionItem(items, value, shift, lang) {
  if (!value)
    return;
  items.push({ value, shift, lang });
}
