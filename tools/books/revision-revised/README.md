# The Revision Revised (Burgon, 1883): the PDF

`books/burgon-revision-revised-1883.pdf` is the whole English book, newly typeset. The reader offers it under the
book's title ("Laai die hele boek in Engels af"), from the `pdf` address in `Assets/Library/shelf.json`.

How it is made:

1. Take the TEI file of Project Gutenberg eBook 36722 (`36722-tei.tei`), the public-domain transcription of the 1883
   edition.
2. `python3 tei2tex.py 36722-tei.tei body.tex` turns it into the book's body. It leaves out the Gutenberg header,
   licence and the transcribers' notes (the edition page credits the transcription instead, as the Gutenberg licence
   allows); sets the overline on contracted Greek words again; keeps the Syriac once, right to left; and puts every
   1883 page number in the margin with a link target, so Burgon's page references and the three indexes still work.
3. `xelatex book.tex`, three times (contents and links). Needs the Cardo font (Greek) and FreeSans (Syriac).

The Afrikaans translation is in `content/burgon-hersiening/`, in parts; its passages give the same 1883 page numbers.
