#!/usr/bin/env node
/**
 * Checks and normalises a `Directory.Packages.props`, so the file reads as a short list of decisions
 * rather than one long block in which a stale version is invisible.
 *
 *   node versions.mjs                   # check Directory.Packages.props in the current directory
 *   node versions.mjs --check <paths>   # check one or more files; change nothing
 *   node versions.mjs --write <paths>   # sort each group, then report what still needs a person
 *   node versions.mjs --help
 *
 * The checks are the rules stated in `references/file-layout.md` and on the Engineering Playbook's
 * Dependency Versions page. Only one of them is mechanical enough to rewrite: sorting a group.
 * Hoisting a version into a property, naming that property and explaining an exception are judgement
 * calls, so the script names the edit it would make and leaves it to the reader.
 *
 * Zero dependencies, and no shell: it reads and writes one text file, so it behaves the same on
 * Windows and on a Linux agent.
 *
 * Exit codes: 0 when nothing is left to fix, 1 when something is. `--write` sorts what it can and
 * then reports, so its exit code is about what remains rather than about what it changed.
 */
import { readFileSync, writeFileSync } from "node:fs";

/** The file a repository keeps its versions in, and what a bare run checks. */
const DEFAULT_FILE = "Directory.Packages.props";

/**
 * What each finding means, in the words of the rule rather than the words of the code.
 * `references/file-layout.md` states each of these in full.
 */
const RULES = {
	PVL0001: "an ItemGroup that holds PackageVersion items names itself, with a Label or a comment",
	PVL0002: "PackageVersion items are sorted by Include within their ItemGroup",
	PVL0003: "a package id is declared once",
	PVL0004: "a PackageVersion declares a version",
	PVL0005: "a $(Property) used as a version is defined in the same file",
	PVL0006: "a version property is referenced by at least one package",
	PVL0007: "a version property covers one product, never a technology",
	PVL0008: "a package uses the property its product already declares",
	PVL0009: "a version that differs from its product's property says why in a comment",
	PVL0010: "two packages of one product that share a version share one property",
};

/** The help text, in the order a reader needs it. */
const USAGE = `Sort, label and rationalise a Directory.Packages.props.

  node versions.mjs                   check ${DEFAULT_FILE} in the current directory
  node versions.mjs --check <path...>  check; change nothing
  node versions.mjs --write <path...>  sort each group in place, then report the rest
  node versions.mjs --help             this text

The rules, by finding code (references/file-layout.md states each with the failure it prevents):
${Object.entries(RULES)
	.map(([code, rule]) => `  ${code}  ${rule}`)
	.join("\n")}

--write only sorts: a property's name, and the reason a version is deliberately ahead of its family,
are decisions this script reports rather than guesses.

Exit codes: 0 when nothing is left to fix, 1 when something is.`;

/**
 * The product a package id belongs to: its leading dotted segment.
 *
 * This is the whole of the ownership rule, and it is deliberately not a search for a technology
 * name. `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` belongs to Aspire, which is why it may share
 * Aspire's property, while `Npgsql.EntityFrameworkCore.PostgreSQL` belongs to Npgsql and may not -
 * even though both contain "EntityFrameworkCore" and both are published for the same EF Core.
 */
function productOf(id) {
	return id.split(".")[0].toLowerCase();
}

/** Sorts ids the way a reader expects a list to be sorted: ignoring case, ordinally. */
function compareIds(left, right) {
	const a = left.toLowerCase();
	const b = right.toLowerCase();

	return a < b ? -1 : a > b ? 1 : 0;
}

/** The number of dotted segments in a prefix; zero for the empty prefix. */
function depth(prefix) {
	return prefix === "" ? 0 : prefix.split(".").length;
}

/** Reports whether an id is the prefix itself, or sits below it. */
function withinPrefix(id, prefix) {
	if (prefix === "") {
		return false;
	}

	const family = prefix.toLowerCase();
	const lower = id.toLowerCase();

	return lower === family || lower.startsWith(`${family}.`);
}

/** The prefix one level up: `Microsoft.EntityFrameworkCore` to `Microsoft`. */
function parentOf(prefix) {
	const segments = prefix.split(".");

	return segments.length > 1 ? segments.slice(0, -1).join(".") : prefix;
}

/** The first two segments of an id, which is as narrow as a sub-namespace gets. */
function subNamespaceOf(id) {
	return id.toLowerCase().split(".").slice(0, 2).join(".");
}

/** Reads a file, keeping its line ending and whether it ended with one. */
function readDocument(path) {
	const text = readFileSync(path, "utf8");
	const eol = text.includes("\r\n") ? "\r\n" : "\n";
	const endsWithNewline = text.endsWith("\n");
	const lines = text.split(/\r?\n/);
	if (endsWithNewline) {
		lines.pop();
	}

	return { path, lines, eol, endsWithNewline };
}

/** Reports whether the line above an index closes a comment, which is how a group or item is explained. */
function closesComment(lines, index) {
	return index >= 0 && lines[index].trimEnd().endsWith("-->");
}

/**
 * The first line of an item's block, which is its comment when it has one.
 *
 * An explanation belongs to the item it explains, so it travels with that item when a group is
 * sorted. The exception is a comment as the first thing in a group: that one explains the group, and
 * moving it to whichever item happened to sort first would attach it to the wrong package.
 */
function commentAbove(lines, group, itemStart, commented) {
	if (!commented || group.items.length === 0) {
		return itemStart;
	}

	let above = itemStart - 1;
	while (above > group.bodyStart && !lines[above].trim().startsWith("<!--")) {
		above--;
	}

	return above > group.bodyStart && lines[above].trim().startsWith("<!--") ? above : itemStart;
}

/**
 * Reads the file into the three things the rules talk about: version properties, ItemGroups, and the
 * PackageVersion items inside them.
 *
 * Nothing is parsed with an XML library on purpose. The file is hand-formatted, and a normaliser that
 * re-serialised it would reformat every line, which buries the one line that changed. Line numbers are
 * kept so a finding can be opened directly.
 */
function parse(document) {
	const { lines } = document;
	const properties = new Map();
	const groups = [];

	let group = null;
	for (let index = 0; index < lines.length; index++) {
		const trimmed = lines[index].trim();

		if (/^<ItemGroup\b/.test(trimmed)) {
			group = {
				line: index + 1,
				label: /Label="([^"]*)"/.exec(trimmed)?.[1] ?? "",
				commented: closesComment(lines, index - 1),
				items: [],
				bodyStart: index + 1,
				bodyEnd: lines.length,
			};
			groups.push(group);
			continue;
		}

		if (group && trimmed.startsWith("</ItemGroup>")) {
			group.bodyEnd = index;
			group = null;
			continue;
		}

		if (group && /^<PackageVersion\b/.test(trimmed)) {
			const start = index;
			while (index < lines.length - 1 && !lines[index].trimEnd().endsWith("/>")) {
				index++;
			}

			const joined = lines.slice(start, index + 1).join(" ");
			const commented = closesComment(lines, start - 1) || joined.includes("<!--");
			group.items.push({
				start: commentAbove(lines, group, start, commented),
				end: index,
				include: /Include="([^"]+)"/.exec(joined)?.[1] ?? "",
				version: /Version="([^"]*)"/.exec(joined)?.[1] ?? null,
				commented,
			});
			continue;
		}

		// A property is matched last, so a PackageVersion can never be mistaken for one.
		const property = /^<([A-Za-z_][A-Za-z0-9_.-]*)>([^<]*)<\/\1>$/.exec(trimmed);
		if (property) {
			properties.set(property[1], { value: property[2].trim(), line: index + 1 });
		}
	}

	return { ...document, properties, groups };
}

/** Joins a dotted prefix into a property name: `Microsoft.EntityFrameworkCore` to `MicrosoftEntityFrameworkCore`. */
function propertyNameFor(prefix) {
	const name = prefix
		.split(".")
		.map((segment) => segment.charAt(0).toUpperCase() + segment.slice(1))
		.join("");

	return `${name}Version`;
}

/** The longest dotted prefix a list of ids shares, which is the family they can be named for. */
function commonPrefix(ids) {
	// Compared without case: two ids differing only in case are one package to NuGet, and a suggestion
	// naming the family from whichever one sorted first would be arbitrary.
	const segments = ids.map((id) => id.toLowerCase().split("."));
	const original = ids[0].split(".");
	let length = 0;
	while (segments.every((parts) => parts.length > length && parts[length] === segments[0][length])) {
		length++;
	}

	return original.slice(0, length).join(".");
}

/** Collects every finding in file order, so a reader fixes the file from the top down. */
function evaluate(document) {
	const findings = [];
	const add = (code, line, message) => findings.push({ code, line, message });

	const packages = [];
	for (const group of document.groups) {
		if (group.items.length === 0) {
			continue;
		}

		if (!group.label && !group.commented) {
			add(
				"PVL0001",
				group.line,
				"the ItemGroup has no Label and no comment above it, so it does not say what it is for",
			);
		}

		const includes = group.items.map((item) => item.include);
		const sorted = [...includes].sort(compareIds);
		if (includes.some((id, index) => id !== sorted[index])) {
			add(
				"PVL0002",
				group.items[0].start + 1,
				`the group is not in alphabetical order: ${includes.join(", ")}; expected ${sorted.join(", ")}`,
			);
		}

		for (const item of group.items) {
			packages.push({ ...item, group });
		}
	}

	const declared = new Map();
	const referenced = new Map();
	for (const item of packages) {
		if (declared.has(item.include)) {
			add(
				"PVL0003",
				item.start + 1,
				`'${item.include}' is declared twice; the first declaration is on line ${declared.get(item.include)}`,
			);
			continue;
		}

		declared.set(item.include, item.start + 1);

		if (item.version === null || item.version === "") {
			add("PVL0004", item.start + 1, `'${item.include}' declares no version`);
			continue;
		}

		const reference = /^\$\(([A-Za-z_][A-Za-z0-9_.-]*)\)$/.exec(item.version);
		item.property = reference ? reference[1] : null;
		if (!item.property) {
			continue;
		}

		if (!document.properties.has(item.property)) {
			add(
				"PVL0005",
				item.start + 1,
				`'${item.include}' uses $(${item.property}), which this file does not define`,
			);
			continue;
		}

		referenced.set(item.property, [...(referenced.get(item.property) ?? []), item]);
	}

	for (const [name, property] of document.properties) {
		if (/version$/i.test(name) && !referenced.has(name)) {
			add(
				"PVL0006",
				property.line,
				`$${name} is declared and never used, so it is either a leftover or a missing PackageVersion`,
			);
		}
	}

	// A property is a claim about one product, and the product is the prefix its packages actually
	// share - not the publisher they happen to have in common. That is what keeps $(PurviewZodSharpVersion)
	// from being asked to cover Purview.ValueObjects.
	for (const [name, items] of referenced) {
		const prefix = commonPrefix(items.map((item) => item.include));

		if (depth(prefix) === 0) {
			const products = [...new Set(items.map((item) => productOf(item.include)))];
			add(
				"PVL0007",
				items[0].start + 1,
				`$(${name}) spans ${products.join(" and ")}, which are different products; give each its own property`,
			);
			continue;
		}

		const strays = items.filter((item) => !inFamily(item, items, prefix) && !item.commented);
		if (strays.length === 0) {
			continue;
		}

		const products = [...new Set(strays.map((item) => productOf(item.include)))];
		add(
			"PVL0007",
			strays[0].start + 1,
			`$(${name}) also carries ${products.join(" and ")}, which is not part of ${prefix}; give it its own property, or say in a comment why it is on this one`,
		);
	}

	dedupeRepeatedLiterals(document, packages, add);

	return findings.sort((left, right) => left.line - right.line);
}

/**
 * Judges each literal version against the family its own product already declares - never against a
 * property that happens to hold the same number for a different product. That is the whole of the smart
 * matching: same number is not the same family, and the longest prefix the packages share is what
 * decides.
 *
 * Two passes, because they answer different questions. The first asks "does a property already exist
 * for this literal?"; the second asks "do these literals need a property?". A literal claimed by the
 * first pass is not offered to the second: its product already has an answer, and the finding is that
 * it is not using it.
 */
function dedupeRepeatedLiterals(document, packages, add) {
	const families = new Map();
	for (const item of packages) {
		if (item.property) {
			families.set(item.property, [...(families.get(item.property) ?? []), item]);
		}
	}

	const candidates = [...families].map(([name, members]) => {
		const prefix = commonPrefix(members.map((member) => member.include));

		return {
			name,
			members,
			// A property with one package names no family yet: its own id is all it covers, so the
			// narrowest defensible claim is one namespace up - OpenTelemetry.Exporter.* - which is still
			// narrower than the publisher and so cannot reach a sibling product.
			prefix: members.length === 1 ? parentOf(prefix) : prefix,
		};
	});

	const claimed = new Set();
	for (const item of packages) {
		if (item.property || item.version === null || item.version === "") {
			continue;
		}

		// The narrowest family wins: a literal is judged against the closest property, not the broadest.
		const own = candidates
			.filter((candidate) => inFamily(item, candidate.members, candidate.prefix))
			.sort((left, right) => depth(right.prefix) - depth(left.prefix))[0];

		if (!own) {
			continue;
		}

		claimed.add(item.include);
		const declared = document.properties.get(own.name)?.value;
		if (declared === item.version) {
			add(
				"PVL0008",
				item.start + 1,
				`'${item.include}' repeats $(${own.name}); reference it so a bump reaches this package too`,
			);
		} else if (!item.commented) {
			add(
				"PVL0009",
				item.start + 1,
				`'${item.include}' is on ${item.version} while $(${own.name}) is ${declared}; if that is deliberate, say why in a comment`,
			);
		}
	}

	const leftovers = packages.filter(
		(item) => !item.property && item.version !== null && item.version !== "" && !claimed.has(item.include),
	);
	if (leftovers.length < 2) {
		return;
	}

	const declaredIds = new Set(packages.map((item) => item.include.toLowerCase()));
	const byVersion = new Map();
	for (const item of leftovers) {
		byVersion.set(item.version, [...(byVersion.get(item.version) ?? []), item]);
	}

	for (const [version, items] of byVersion) {
		if (items.length < 2) {
			continue;
		}

		for (const family of splitByProduct(items, declaredIds)) {
			// The same id twice is PVL0003's finding, not a family: it is one package, declared twice.
			const ids = [...new Set(family.map((item) => item.include))].sort(compareIds);
			if (ids.length < 2) {
				continue;
			}

			add(
				"PVL0010",
				family[0].start + 1,
				`${ids.join(" and ")} all declare ${version}; declare $${propertyNameFor(commonPrefix(ids))} once and reference it`,
			);
		}
	}
}

/**
 * Reports whether an item belongs to the family a prefix names.
 *
 * A prefix of two segments or more is a product line, so everything below it belongs to it. A single
 * segment is a publisher, which is why the claim narrows to the sub-namespace the family already
 * covers: `OpenTelemetry.Instrumentation.*` is one family even when only part of it shares a version,
 * while `Purview.ZodSharp` and `Purview.ValueObjects` only ever share the publisher.
 */
function inFamily(item, members, prefix) {
	if (!withinPrefix(item.include, prefix)) {
		return false;
	}

	if (depth(prefix) > 1 || item.include.toLowerCase() === prefix.toLowerCase()) {
		return true;
	}

	const covered = new Set(members.map((member) => subNamespaceOf(member.include)));

	return covered.has(subNamespaceOf(item.include));
}

/**
 * Splits a set of literals into the products they actually belong to.
 *
 * Two segments is a product line - `Purview.ZodSharp` beside `Purview.ZodSharp.AspNetCore`. One segment
 * is a product only when the root package id is declared too (`TUnit` beside `TUnit.Core`); otherwise
 * it is a publisher, and `Purview.ZodSharp` is not "Purview", so the set is judged one level down. That
 * split is the difference between one sensible property and one that couples two release trains.
 */
function splitByProduct(items, declaredIds) {
	const prefix = commonPrefix(items.map((item) => item.include));
	if (depth(prefix) > 1 || (depth(prefix) === 1 && declaredIds.has(prefix.toLowerCase()))) {
		return [items];
	}

	const buckets = new Map();
	for (const item of items) {
		const key = subNamespaceOf(item.include);
		buckets.set(key, [...(buckets.get(key) ?? []), item]);
	}

	// One bucket means the split found nothing narrower to say, so the set is not a family at all.
	if (buckets.size < 2) {
		return [];
	}

	return [...buckets.values()].flatMap((bucket) => splitByProduct(bucket, declaredIds));
}


/**
 * Rewrites each ItemGroup so its items are in alphabetical order, keeping every line's own text.
 *
 * Reordering a group's items moves the same set of lines within the same span, so the array length
 * never changes and the indices `parse` recorded stay valid for the next group. A group whose body
 * holds anything other than items and blank lines is left alone: a comment between two items belongs
 * to one of them, and guessing which is how a normaliser deletes somebody's explanation.
 */
function sortGroups(document) {
	const lines = [...document.lines];
	const unsortable = new Set();
	let changed = false;

	for (const group of document.groups) {
		if (group.items.length < 2) {
			continue;
		}

		const ordered = [...group.items].sort((left, right) => compareIds(left.include, right.include));
		if (group.items.every((item, index) => item === ordered[index])) {
			continue;
		}

		const spans = new Set(group.items.flatMap((item) => range(item.start, item.end)));
		const body = range(group.bodyStart, group.bodyEnd - 1);
		if (body.some((index) => !spans.has(index))) {
			unsortable.add(group.line);
			continue;
		}

		const items = ordered.flatMap((item) => lines.slice(item.start, item.end + 1));
		lines.splice(group.bodyStart, group.bodyEnd - group.bodyStart, ...items);
		changed = true;
	}

	return { lines, changed, unsortable };
}

/** The line indices from `start` to `end`, inclusive. */
function range(start, end) {
	const indices = [];
	for (let index = start; index <= end; index++) {
		indices.push(index);
	}

	return indices;
}

/** Prints findings the way a compiler does, so a reader can jump to each line. */
function report(document, findings, unsortable) {
	if (findings.length === 0) {
		console.log(`${document.path}: no findings.`);
		return;
	}

	console.log(document.path);
	for (const finding of findings) {
		console.log(`  line ${finding.line}  ${finding.code}  ${finding.message}`);
	}

	for (const line of unsortable) {
		console.log(
			`  line ${line}  note  a comment inside the group stops the sort, so it was left alone; move the comment above the group and re-run`,
		);
	}
}

/** Parses the arguments, refusing an unknown one rather than quietly doing something else. */
function parseArguments(argv) {
	const paths = [];
	const options = { write: false, help: false };

	for (const argument of argv) {
		if (argument === "--check") {
			options.write = false;
		} else if (argument === "--write") {
			options.write = true;
		} else if (argument === "--help" || argument === "-h") {
			options.help = true;
		} else if (argument.startsWith("-")) {
			throw new Error(`Unknown argument '${argument}'. Use --check, --write or --help.`);
		} else {
			paths.push(argument);
		}
	}

	return { ...options, paths: paths.length > 0 ? paths : [DEFAULT_FILE] };
}

function main(argv) {
	let options;
	try {
		options = parseArguments(argv);
	} catch (error) {
		console.error(error.message);
		return 1;
	}

	if (options.help) {
		console.log(USAGE);
		return 0;
	}

	let remaining = 0;
	for (const path of options.paths) {
		let document;
		try {
			document = parse(readDocument(path));
		} catch (error) {
			// A path typo must not read as "nothing to fix", which is how a check quietly stops running.
			console.error(`${path}: ${error.code === "ENOENT" ? "not found" : error.message}`);
			remaining++;
			continue;
		}

		let unsortable = [];

		if (options.write) {
			const sorted = sortGroups(document);
			unsortable = [...sorted.unsortable];
			if (sorted.changed) {
				writeFileSync(
					document.path,
					sorted.lines.join(document.eol) + (document.endsWithNewline ? document.eol : ""),
				);
			}
		}

		// Read back what is on disk rather than trusting the edit, so a finding describes the file a
		// reviewer will see.
		const written = options.write ? parse(readDocument(document.path)) : document;
		const findings = evaluate(written);
		report(written, findings, unsortable);
		remaining += findings.length;
	}

	if (remaining > 0) {
		console.error(`\n${remaining} finding(s). references/file-layout.md states each rule in full.`);
	}

	return remaining > 0 ? 1 : 0;
}

process.exitCode = main(process.argv.slice(2));

