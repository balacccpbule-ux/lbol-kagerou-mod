"""Generate the two card-catalog sources together, or check them without writing."""
import argparse
from pathlib import Path

import generate_registration as registration
import generate_specs as specs


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true', help='fail if a generated file is stale')
    args = parser.parse_args()
    data, cards = specs.load_cards()
    records = specs.build_records(cards)
    ids = registration.collect_ids(cards)
    outputs = {
        Path(specs.OUT_CS): specs.render(data, records),
        Path(registration.OUT_CS): registration.render(data, ids),
    }
    stale = [path for path, text in outputs.items()
             if not path.exists() or path.read_text('utf-8-sig') != text]
    if args.check and stale:
        raise SystemExit('Card catalog drift: '+', '.join(p.name for p in stale)+
                         '. Review approved-cards.json and run Tools/generate_card_catalog.py.')
    for path in stale:
        path.write_text(outputs[path], encoding='utf-8', newline='\n')
    print(f'Card catalog OK: {len(records)} specs, {len(ids)} generated and {len(records)-len(ids)} dedicated definitions.')


if __name__=='__main__':
    main()
