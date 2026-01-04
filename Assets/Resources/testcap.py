import csv
import re

input_file = "places.csv"
output_file = "country-text.txt"

# Allow only A–Z letters and spaces
pattern = re.compile(r'^[A-Za-z ]+$')

places_set = set()


def is_ascii_alpha(s):
    return bool(pattern.match(s))


with open(input_file, "r", encoding="utf-8") as f:
    reader = csv.DictReader(f)
    for row in reader:
        for key in ["name1", "country", "subcountry", "name2", "state_name", "country_name"]:
            value = row[key].strip()
            if is_ascii_alpha(value):
                places_set.add(value)

with open(output_file, "w", encoding="utf-8") as f:
    for item in sorted(places_set):
        f.write(item + "\n")

print("Done! Created:", output_file)
