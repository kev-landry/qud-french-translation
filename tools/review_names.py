#!/usr/bin/env python3
"""Suggest French gender and number for human review; never edit a game table."""
import argparse
import csv
import re
import xml.etree.ElementTree as ET
from collections import Counter
from pathlib import Path

LANG = Path(__file__).resolve().parents[1] / 'languages/lang-fr'
ARTICLE = re.compile(r"^(?:(?:le|la|les|un|une|des|du|de la)\s|(?:de )?l['’])", re.I)
WORD = re.compile(r'[^\W_]+(?:-[^\W_]+)*')
FEMININE = ('tion', 'sion', 'té', 'ette', 'ance', 'ence', 'ure', 'ade', 'ée', 'euse')
MASCULINE = ('age', 'ment', 'isme', 'oir', 'eau', 'ier', 'teur')


def visible_name(value):
    return re.sub(r'\{\{[^{}|]*\||\}\}|&&|\^\^|[&^].',
                  lambda m: m[0][0] if m[0] in ('&&', '^^') else '', value).strip()


def named_objects(root):
    if root.tag == 'objects':
        for obj in root.findall('object'):
            for part in obj.findall('part[@DisplayName]'):
                yield obj, part.get('DisplayName')


def suggest(name, lexicon):
    """Scores express strength of evidence, not statistical probabilities."""
    text = visible_name(name).casefold()
    match = WORD.search(ARTICLE.sub('', text))
    if not match or text.startswith('='):
        return '', '?', '?', 0, 'dynamic or missing word'
    head = match[0]
    if text.startswith(('les ', 'des ')):
        number, score = 'pl', 100
    elif text.startswith(('le ', 'la ', 'un ', 'une ', "l'", 'l’')):
        number, score = 'sg', 100
    elif head.endswith(('s', 'x', 'z')):
        number, score = ('sg', 55) if head in lexicon or head.endswith('z') else ('pl', 70)
    else:
        number, score = 'sg', 95

    stem = head
    if number == 'pl' and head.endswith(('s', 'x')):
        stem = head[:-1]
    if head in lexicon:
        gender, reason = lexicon[head], 'lexicon'
    elif stem in lexicon:
        gender, reason = lexicon[stem], 'possible plural'
        score = min(score, 75)
    elif stem.endswith(FEMININE + MASCULINE):
        gender = 'f' if stem.endswith(FEMININE) else 'm'
        reason = 'ending'
        score = min(score, 65)
    else:
        gender, reason = 'm', 'weak default'
        score = min(score, 20)
    if text.startswith(('la ', 'une ', 'le ', 'un ')):
        article_gender = 'f' if text.startswith(('la ', 'une ')) else 'm'
        if reason == 'lexicon' and gender != article_gender:
            score, reason = 40, 'article conflicts with lexicon'
        elif reason != 'lexicon':
            gender, score, reason = article_gender, 80, 'article'
    return head, gender, number, score, reason


def review(directory, output, threshold):
    lexicon = {}
    for line in (directory / 'GRAMMAR/genders.tsv').read_text(encoding='utf-8-sig').splitlines():
        if line.strip() and not line.lstrip().startswith('#'):
            noun, gender = line.strip().split('\t')
            lexicon[noun.strip().casefold()] = gender.strip()
    writer = csv.writer(output, delimiter='\t', lineterminator='\n')
    writer.writerow(['file', 'blueprint', 'display', 'declared', 'head', 'suggested', 'number',
                     'confidence', 'evidence', 'status'])
    counts = Counter()
    for path in sorted(directory.glob('*.fr.xml')):
        for obj, name in named_objects(ET.parse(path).getroot()):
            grammar = obj.find('xtagGrammar')
            declared = grammar.get('gender', '') if grammar is not None else ''
            guess = suggest(name, lexicon)
            conflict = declared and declared != guess[1]
            status = 'review' if conflict or guess[3] < threshold or guess[1] == '?' else 'candidate'
            writer.writerow([path.name, obj.get('Name'), name, declared, *guess, status])
            counts[status] += 1
    return counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('output', type=Path, help='TSV review file')
    parser.add_argument('--lang', type=Path, default=LANG)
    parser.add_argument('--threshold', type=int, default=90)
    args = parser.parse_args()
    if not 0 <= args.threshold <= 100:
        parser.error('threshold must be between 0 and 100')
    if args.output.suffix != '.tsv' or args.output.resolve().is_relative_to(args.lang.resolve()):
        parser.error('choose a .tsv file outside the language directory')
    with args.output.open('w', encoding='utf-8', newline='') as output:
        counts = review(args.lang, output, args.threshold)
    print(f"Names: {counts.total()}, review: {counts['review']}, candidates: {counts['candidate']}")


if __name__ == '__main__':
    main()
