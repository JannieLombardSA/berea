#!/usr/bin/env python3
"""Turn the Project Gutenberg TEI transcription of Burgon's
"The Revision Revised" (1883) into a LuaLaTeX book body.

Usage: tei2tex.py <source.tei> <body.tex>

What it does to the transcription, and why:
  * The PG header, licence and transcriber's note are left out; the
    edition notice in book.tex credits the transcription instead.
  * Underlined Greek (the transcriber's stand-in for the overline that
    marks a contracted word such as ΘΣ) is set with an overline again.
  * Syriac was given twice, in logical and in reversed order; only the
    logical form is kept and it is set right to left.
  * Every original page break becomes a page number in the margin with a
    link target, so the page references in the text and in the three
    indexes still lead to the right place.
"""

import re
import sys

from lxml import etree

SYRIAC = re.compile(r"[\u0700-\u074F]+(?:[ \u00A0][\u0700-\u074F]+)*")


def latex_escape(text):
    """Escape the characters LaTeX treats as commands."""
    table = {
        "\\": r"\textbackslash{}", "{": r"\{", "}": r"\}", "$": r"\$",
        "&": r"\&", "#": r"\#", "%": r"\%", "^": r"\textasciicircum{}",
        "_": r"\_", "~": r"\textasciitilde{}",
    }
    out = "".join(table.get(ch, ch) for ch in text)
    # A run of Syriac is set right to left in its own font.
    out = SYRIAC.sub(lambda m: r"\syr{" + m.group(0) + "}", out)
    # Hebrew aleph is the siglum of Codex Sinaiticus. Boxed on its own so
    # that a following stop or comma is not moved to its left.
    out = out.replace("\u05D0", r"\alephsig{}")
    return out


def load(path):
    """Read the TEI, dropping the DOCTYPE and the two named entities."""
    raw = open(path, encoding="utf-8").read()
    raw = re.sub(r"<!DOCTYPE.*?\]>", "", raw, flags=re.S)
    raw = raw.replace("&mdash;", "\u2014")
    # Keep the logical-order Syriac only: drop "(or <reversed form>)".
    raw = re.sub(r"\s*\(or [^()]*[\u0700-\u074F][^()]*\)", "", raw)
    return etree.fromstring(raw.encode("utf-8"))


class Writer:
    """Walks the TEI tree and writes LaTeX."""

    def __init__(self):
        self.quote_depth = 0
        self.in_index = False
        self.in_table = False
        self.held_pages = []

    # ----- inline content -------------------------------------------------

    def inline(self, el):
        """The LaTeX for an element's text, children and tails."""
        parts = [latex_escape(norm(el.text))] if el.text else []
        for child in el:
            parts.append(self.element(child))
            if child.tail:
                parts.append(latex_escape(norm(child.tail)))
        return "".join(parts)

    def element(self, el):
        tag = el.tag if isinstance(el.tag, str) else ""
        handler = getattr(self, "tag_" + tag, None)
        if handler is None:
            return self.inline(el)
        return handler(el)

    def tag_emph(self, el):
        return r"\emph{" + self.inline(el) + "}"

    def tag_foreign(self, el):
        return r"\emph{" + self.inline(el) + "}"

    def tag_hi(self, el):
        rend = el.get("rend", "")
        body = self.inline(el)
        if rend == "italic":
            return r"\emph{" + body + "}"
        if rend == "smallcaps":
            return r"\textsc{" + body + "}"
        if rend == "bold":
            return r"\textbf{" + body + "}"
        if rend == "text-decoration: underline":
            return r"\contraction{" + body + "}"
        if rend == "vertical-align: super":
            return r"\textsuperscript{" + body + "}"
        return body

    def tag_q(self, el):
        """Quotation marks: double outside, single inside, alternating.
        rend='pre' opens a quotation that runs on into the next paragraph."""
        self.quote_depth += 1
        body = self.inline(el)
        self.quote_depth -= 1
        if self.quote_depth % 2 == 0:
            open_mark, close_mark = "\u201C", "\u201D"
        else:
            open_mark, close_mark = "\u2018", "\u2019"
        if el.get("rend") == "pre":
            return open_mark + body
        return open_mark + body + close_mark

    def tag_lb(self, el):
        return r"\\\relax" + "\n"

    def tag_ref(self, el):
        target = el.get("target", "")
        return r"\hyperlink{" + target + "}{" + self.inline(el) + "}"

    def tag_anchor(self, el):
        return r"\hypertarget{" + el.get("id") + "}{}"

    def tag_pb(self, el):
        if self.in_index:
            return ""
        number = el.get("n")
        if self.in_table:
            # A margin note cannot sit between table rows; hold it for the
            # next cell.
            self.held_pages.append(number)
            return ""
        return r"\origpage{" + number.lstrip("0") + "}"

    def tag_note(self, el):
        paras = el.findall("p")
        if paras:
            body = "\n\n".join(self.inline(p).strip() for p in paras)
        else:
            body = self.inline(el).strip()
        return r"\footnote{" + body + "}"

    def tag_index(self, el):
        return ""

    def tag_divGen(self, el):
        return ""

    # ----- block content --------------------------------------------------

    def block(self, el):
        """The LaTeX for a block-level element."""
        tag = el.tag if isinstance(el.tag, str) else ""
        if tag == "p":
            return self.paragraph(el)
        if tag == "quote":
            return self.quotation(el)
        if tag == "lg":
            return self.linegroup(el)
        if tag == "table":
            return self.table(el)
        if tag == "div":
            return self.division(el, level=2)
        if tag in ("pb", "anchor", "index", "divGen"):
            return self.element(el) + "\n"
        if tag == "head":
            return ""
        return self.inline(el)

    def paragraph(self, el):
        rend = el.get("rend", "")
        text = self.inline(el).strip()
        if not text:
            return ""
        if "text-align: center" in rend:
            return "\\begin{center}" + text + "\\end{center}\n\n"
        return text + "\n\n"

    def quotation(self, el):
        inner = []
        if el.text and el.text.strip():
            inner.append(latex_escape(norm(el.text)))
        for child in el:
            if child.tag in ("p", "lg", "table"):
                inner.append(self.block(child))
            else:
                inner.append(self.element(child))
            if child.tail and child.tail.strip():
                inner.append(latex_escape(norm(child.tail)))
        return "\\begin{quotation}\n" + "".join(inner).strip() + "\n\\end{quotation}\n\n"

    def linegroup(self, el):
        lines = []
        for child in el:
            if child.tag == "l":
                text = self.inline(child).strip()
                if self.in_index:
                    indent = "\\indexsub " if child.get("rend") == "margin-left: 2" else ""
                    lines.append("\\indexline{" + indent + text + "}")
                else:
                    lines.append(text)
            else:
                lines.append(self.element(child))
        if self.in_index:
            return "\n".join(lines) + "\n\n"
        return "\\begin{lines}\n" + " \\\\\\relax\n".join(l for l in lines if l.strip()) + "\n\\end{lines}\n\n"

    def table(self, el):
        rows = el.findall("row")
        columns = len(rows[0].findall("cell"))
        widths = {2: ["0.47"] * 2, 3: ["0.52", "0.2", "0.2"]}[columns]
        spec = "".join(r"p{" + w + r"\linewidth}" for w in widths)
        out = ["\\begin{longtable}{@{}" + spec + "@{}}\n"]
        self.in_table = True
        for index, row in enumerate(rows):
            cells = []
            for cell in row.findall("cell"):
                text = self.inline(cell).strip()
                if self.held_pages:
                    text = "".join(r"\origpage{" + n.lstrip("0") + "}" for n in self.held_pages) + text
                    self.held_pages = []
                cells.append(text)
            out.append(" & ".join(cells) + r" \\[4pt]" + "\n")
            if index == 0:
                out.append("\\midrule\n\\endhead\n")
        self.in_table = False
        out.append("\\end{longtable}\n")
        tail_pages = "".join(r"\origpage{" + n.lstrip("0") + "}" for n in self.held_pages)
        self.held_pages = []
        return "".join(out) + tail_pages + "\n\n"

    def division(self, el, level):
        head = el.find("head")
        title = self.inline(head).strip() if head is not None else ""
        is_index = title.startswith("Index")
        out = []
        if title:
            if level == 1:
                # Indexes carry long titles; the running head uses "Index I".
                short = title.split(",")[0] if is_index else title
                out.append("\\bookchapter[" + short + "]{" + title + "}\n\n")
            else:
                out.append("\\booksection{" + title + "}\n\n")
        if is_index:
            self.in_index = True
            out.append("\\begin{bookindex}\n")
        first_text = True
        for child in el:
            if child.tag == "head":
                continue
            if child.tag == "div":
                out.append(self.division(child, level + 1))
            else:
                out.append(self.block(child))
        if is_index:
            out.append("\\end{bookindex}\n")
            self.in_index = False
        return "".join(out)

    def body(self, body):
        out = []
        divs_seen = 0
        for child in body:
            if child.tag == "div":
                divs_seen += 1
                if divs_seen == 1:
                    # The opening page: Scrivener's verdict on Westcott and
                    # Hort, before the Dedication. Drop the transcriber's
                    # note that opens it.
                    note = child.find("p")
                    if note is not None and "Transcriber" in "".join(note.itertext()):
                        child.remove(note)
                    out.append("\\begin{epigraphpage}\n")
                    for sub in child:
                        out.append(self.block(sub))
                    out.append("\\end{epigraphpage}\n")
                    continue
                out.append(self.division(child, level=1))
            else:
                out.append(self.block(child))
        return "".join(out)


def norm(text):
    """Collapse the source's line-wrapping whitespace."""
    return re.sub(r"[ \t\r\n]+", " ", text)


def main():
    source, target = sys.argv[1], sys.argv[2]
    root = load(source)
    body = root.find(".//body")
    tex = Writer().body(body)
    # Tidy spaces left at paragraph starts and before footnotes.
    tex = re.sub(r"[ ]+\n", "\n", tex)
    tex = re.sub(r"\n[ ]+", "\n", tex)
    # A page mark just before a new chapter belongs on the chapter's page.
    tex = re.sub(r"(\\origpage\{\w+\}\n\\hypertarget\{\w+\}\{\}\n)(\\bookchapter\[[^\n]*\}\n)",
                 r"\2\1", tex)
    # The roman-numbered front matter ends where Article I begins.
    tex = tex.replace("\\bookchapter[Article I.", "\\mainmatter\n\\bookchapter[Article I.", 1)
    with open(target, "w", encoding="utf-8") as handle:
        handle.write(tex)


if __name__ == "__main__":
    main()
