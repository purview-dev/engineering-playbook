#!/usr/bin/env node
/**
 * Lists every skill and package the purview-dev estate publishes, grouped by the project that
 * publishes it, and installs the skills of the projects a person selects.
 *
 * Selection is per project, never per skill. A project's skills are written to be read together -
 * a quickstart names its diagnostics skill, a modelling skill names its interop skill - and the
 * skills CLI installs them from one clone of one repository. Picking three of a project's five
 * skills leaves the other two named in prose and missing on disk.
 *
 * The data is purview.dev's, not this skill's. The site rebuilds from every project's own catalogue
 * record and skills folder, nightly when anything upstream changed, and publishes the result as
 * `/inventory.json`. This script finds that document the way any client should - through the RFC 9727
 * API catalog at `/.well-known/api-catalog` - rather than keeping a copy of its own, so there is one
 * source of truth. If the catalog lists no inventory (a site that predates it), the script falls back
 * to `/skills.json` and `/discover.json`, which name each project's primary package only, and says so.
 *
 * Zero dependencies. It reads the current repository's skills-lock.json to show what is already
 * installed, prints the install commands, and runs them only when --install is passed.
 *
 *   node catalogue.mjs                         list every project
 *   node catalogue.mjs --show results          one project's skills, descriptions and packages
 *   node catalogue.mjs --select results,unions print the install commands for those projects
 *   node catalogue.mjs --select results --install --agent claude-code
 *   node catalogue.mjs --json                  the same data, for an agent to read
 *
 * Exit codes: 0 on success; 1 on a mistake worth stopping for - an unknown project, an unknown
 * argument, an unreachable or malformed source, or an install that failed.
 */
import { spawnSync } from "node:child_process";
import { existsSync, readFileSync } from "node:fs";
import { join, resolve } from "node:path";

/** The site that publishes the estate's inventory. */
const DEFAULT_ORIGIN = "https://purview.dev";

/** The inventory schema this script reads. */
const INVENTORY_SCHEMA = 1;

/** The `skills.json` schema the fallback reads. */
const SKILLS_SCHEMA = 2;

/** How the inventory is told apart from the origin's other `service-desc` links. */
const INVENTORY_TITLE_PREFIX = "Purview inventory";

/** The documented usage. */
const HELP = `List the purview-dev estate's skills and packages, per project, and install by project.

  node catalogue.mjs                       list every project; * marks one already installed here
  node catalogue.mjs --show <name>[,<name>] the project's skills with their descriptions, and its packages
  node catalogue.mjs --select <name>[,<name>]
                                           print the command that installs every skill of each project
  node catalogue.mjs --select <...> --install
                                           run those commands from the repository root
  node catalogue.mjs --agent <id>          pass -a <id> to the skills CLI; repeatable
  node catalogue.mjs --json                print JSON rather than text
  node catalogue.mjs --where               print which documents would be read, and stop

The data is read from purview.dev: /.well-known/api-catalog, then the inventory it lists.

  --origin <url>        read another origin (a preview deployment)
  --api-catalog <path>  read a recorded API catalog instead of fetching it
  --inventory <path>    read a recorded inventory instead of fetching it
  --skills <path>       read a recorded skills.json (the fallback) instead of fetching it
  --discover <path>     read a recorded discover.json (the fallback) instead of fetching it
  --lock <path>         read this skills-lock.json instead of the repository's
  --help                this text

Selection is per project. There is no per-skill option: a project's skills refer to each other, and a
partial install leaves the references dangling.`;

/** Parses the command line. Unknown arguments are a mistake worth failing on. */
function parseArguments(argv) {
	const options = {
		show: [],
		select: [],
		install: false,
		agents: [],
		origin: DEFAULT_ORIGIN,
		apiCatalog: null,
		inventory: null,
		skills: null,
		discover: null,
		lock: null,
		json: false,
		where: false,
		help: false,
	};

	const valueOf = (index, flag) => {
		const value = argv[index];
		if (!value || value.startsWith("--")) {
			throw new Error(`${flag} needs a value.`);
		}

		return value;
	};

	const names = (value) =>
		value
			.split(",")
			.map((name) => name.trim())
			.filter((name) => name.length > 0);

	const paths = { "--api-catalog": "apiCatalog", "--inventory": "inventory", "--skills": "skills", "--discover": "discover", "--lock": "lock" };

	for (let index = 0; index < argv.length; index++) {
		const argument = argv[index];
		if (argument === "--help" || argument === "-h") {
			options.help = true;
		} else if (argument === "--show") {
			options.show.push(...names(valueOf(++index, argument)));
		} else if (argument === "--select") {
			options.select.push(...names(valueOf(++index, argument)));
		} else if (argument === "--install") {
			options.install = true;
		} else if (argument === "--agent") {
			options.agents.push(valueOf(++index, argument));
		} else if (argument === "--origin") {
			options.origin = valueOf(++index, argument).replace(/\/+$/, "");
		} else if (argument in paths) {
			options[paths[argument]] = valueOf(++index, argument);
		} else if (argument === "--json") {
			options.json = true;
		} else if (argument === "--where") {
			options.where = true;
		} else if (argument === "--skill" || argument === "-s") {
			throw new Error(
				"Selection is per project, not per skill. Pass --select <project>; every skill the project publishes is installed.",
			);
		} else {
			throw new Error(`Unknown argument '${argument}'. Run with --help.`);
		}
	}

	if (options.install && options.select.length === 0) {
		throw new Error("--install needs --select <project>, so it is clear what is being installed.");
	}

	return options;
}

/** Parses JSON text, naming the source when it is not JSON. */
function parseJson(text, origin) {
	try {
		return JSON.parse(text.replace(/^\uFEFF/, ""));
	} catch {
		throw new Error(`${origin} is not valid JSON.`);
	}
}

/** Reads a recorded file, or fetches the URL. A 404 is reported as null so a caller can fall back. */
async function read(recorded, url) {
	if (recorded) {
		return { document: parseJson(readFileSync(recorded, "utf8"), recorded), origin: recorded };
	}

	let response;
	try {
		response = await fetch(url, { headers: { "User-Agent": "purview-estate-catalogue", Accept: "application/json, application/linkset+json" } });
	} catch (error) {
		throw new Error(`could not reach ${url} (${error.message}). The catalogue is read from purview.dev; check the network.`);
	}

	if (response.status === 404) {
		return null;
	}

	if (!response.ok) {
		throw new Error(`GET ${url} returned ${response.status} ${response.statusText}.`);
	}

	return { document: parseJson(await response.text(), url), origin: url };
}

/**
 * The inventory URL the API catalog lists: the origin entry's `service-desc` whose title names the
 * inventory, or failing a title, whose path is `/inventory.json`. Null when the catalog lists none.
 */
function inventoryLink(catalog, origin) {
	const linkset = Array.isArray(catalog?.linkset) ? catalog.linkset : [];
	const anchor = `${origin}/`;
	const site = linkset.find((entry) => entry?.anchor === anchor) ?? linkset[0];
	const links = Array.isArray(site?.["service-desc"]) ? site["service-desc"] : [];
	const byTitle = links.find((link) => typeof link?.title === "string" && link.title.startsWith(INVENTORY_TITLE_PREFIX));
	const byPath = links.find((link) => typeof link?.href === "string" && /\/inventory\.json$/.test(link.href));
	return (byTitle ?? byPath)?.href ?? null;
}

/** Normalises an inventory document's project into the shape this script prints. */
function fromInventory(project) {
	return {
		id: project.id,
		name: project.name ?? project.id,
		description: project.description ?? "",
		repository: project.repository,
		status: project.status ?? "stable",
		docs: project.docs ?? null,
		packages: (project.packages ?? []).map((pkg) => ({
			id: pkg.id,
			registry: pkg.registry ?? "nuget",
			primary: pkg.primary === true,
			description: pkg.description ?? null,
			url: pkg.url ?? null,
		})),
		skills: (project.skills ?? []).map((skill) => ({ name: skill.name, description: skill.description ?? null, url: skill.url ?? null })),
	};
}

/**
 * The fallback for a site that predates `/inventory.json`: projects from `discover.json`, skills from
 * `skills.json`. `discover.json` names the primary package only, so `packagesComplete` is false and
 * the listing says so rather than presenting one package as all of them.
 */
function fromSkillsAndDiscover(skills, discover) {
	if (skills.schema !== SKILLS_SCHEMA || !Array.isArray(skills.projects)) {
		throw new Error(`skills.json is schema ${skills.schema}; this script reads ${SKILLS_SCHEMA}. Update the skill with \`npx skills update\`.`);
	}

	const bySlug = new Map((discover.projects ?? []).map((project) => [project.slug, project]));
	const ids = new Set([...bySlug.keys(), ...skills.projects.map((project) => project.id)]);
	return [...ids]
		.map((id) => {
			const site = bySlug.get(id);
			const published = skills.projects.find((project) => project.id === id);
			return {
				id,
				name: site?.name ?? published?.name ?? id,
				description: site?.description ?? "",
				repository: site?.repository ?? published?.repository,
				status: site?.status ?? "stable",
				docs: site?.docs ?? null,
				packages: site?.package ? [{ id: site.package.id, registry: site.package.id.startsWith("@") ? "npm" : "nuget", primary: true, description: null, url: site.package.url ?? null }] : [],
				skills: (published?.skills ?? []).map((skill) => ({ name: skill.name, description: skill.description ?? null, url: skill.url ?? null })),
			};
		})
		.filter((project) => project.status !== "archived" && project.repository);
}

/** The estate, from the inventory the API catalog lists, or from the fallback. */
async function loadEstate(options) {
	const catalogUrl = `${options.origin}/.well-known/api-catalog`;

	if (options.inventory && !options.apiCatalog) {
		return describe(await read(options.inventory, null), "inventory");
	}

	const catalog = await read(options.apiCatalog, catalogUrl);
	const link = catalog ? inventoryLink(catalog.document, options.origin) : null;

	if (options.where) {
		return { where: link ? { catalog: catalog.origin, inventory: link } : { catalog: catalog?.origin ?? catalogUrl, inventory: null, fallback: [`${options.origin}/skills.json`, `${options.origin}/discover.json`] } };
	}

	if (link) {
		const inventory = await read(options.inventory, link);
		if (inventory) {
			return describe(inventory, "inventory");
		}

		process.stderr.write(`warning: the API catalog lists ${link}, but it returned 404; falling back\n`);
	}

	const skills = await read(options.skills, `${options.origin}/skills.json`);
	const discover = await read(options.discover, `${options.origin}/discover.json`);
	if (!skills || !discover) {
		throw new Error(`${options.origin} publishes neither an inventory nor skills.json and discover.json.`);
	}

	process.stderr.write(
		"warning: the API catalog lists no inventory, so packages come from discover.json, which names each project's primary package only\n",
	);
	return { projects: fromSkillsAndDiscover(skills.document, discover.document), origin: `${skills.origin} + ${discover.origin}`, packagesComplete: false };
}

/** Validates an inventory document and normalises its projects. */
function describe(read, kind) {
	const document = read.document;
	if (document.schema !== INVENTORY_SCHEMA || !Array.isArray(document.projects)) {
		throw new Error(`${read.origin} is ${kind} schema ${document.schema}; this script reads ${INVENTORY_SCHEMA}. Update the skill with \`npx skills update\`.`);
	}

	return { projects: document.projects.map(fromInventory), origin: read.origin, packagesComplete: true };
}

/** The root of the repository the command was run in, or the current directory outside one. */
function repositoryRoot() {
	const result = spawnSync("git", ["rev-parse", "--show-toplevel"], { encoding: "utf8" });
	return result.status === 0 ? result.stdout.trim() : process.cwd();
}

/**
 * The projects the current repository already installs skills from, read from skills-lock.json.
 * A lock records a `source` per skill; a project is installed when any of its skills is.
 */
function installedSources(lockPath) {
	if (!existsSync(lockPath)) {
		return new Set();
	}

	const lock = parseJson(readFileSync(lockPath, "utf8"), lockPath);
	return new Set(
		Object.values(lock.skills ?? {})
			.map((entry) => (entry?.source ?? "").replace(/[#@].*$/, "").toLowerCase())
			.filter((source) => source.length > 0),
	);
}

/** Resolves project names, failing on any the estate does not hold. */
function resolveProjects(projects, names) {
	const byName = new Map(projects.map((project) => [project.id.toLowerCase(), project]));
	const unknown = names.filter((name) => !byName.has(name.toLowerCase()));
	if (unknown.length > 0) {
		throw new Error(`Not a project in the estate: ${unknown.join(", ")}. Known projects: ${projects.map((project) => project.id).join(", ")}.`);
	}

	return [...new Set(names.map((name) => byName.get(name.toLowerCase())))];
}

/** The skills CLI arguments that install every skill of one project, for a spawn rather than a shell. */
function installArguments(project, agents) {
	return ["skills", "add", project.repository, "--skill", "*", "-y", ...agents.flatMap((agent) => ["-a", agent])];
}

/** The same command, as a person would type it. */
function installCommand(project, agents) {
	return project.skills.length === 0
		? null
		: [`npx skills add ${project.repository} --skill '*' -y`, ...agents.map((agent) => `-a ${agent}`)].join(" ");
}

/** Prints the whole estate, one line per project. */
function printList(estate, installed) {
	console.log(`purview-dev estate: ${estate.projects.length} projects, from ${estate.origin}`);
	console.log("Select by project; every skill a project publishes is installed together. * = already installed here.");
	if (!estate.packagesComplete) {
		console.log("Packages: primary only - this origin publishes no inventory yet.");
	}

	console.log("");
	const width = Math.max(...estate.projects.map((project) => project.id.length));
	for (const project of estate.projects) {
		const mark = installed.has(project.repository.toLowerCase()) ? "*" : " ";
		const skills = project.skills.length;
		const packages = project.packages.length;
		console.log(
			`${mark} ${project.id.padEnd(width)}  ${String(skills).padStart(2)} skill${skills === 1 ? " " : "s"}  ${String(packages).padStart(2)} package${packages === 1 ? " " : "s"}  ${project.description}`,
		);
	}
}

/** Prints one project in full: its skills with their triggers, and its packages. */
function printProject(project, installed, packagesComplete) {
	const state = installed.has(project.repository.toLowerCase()) ? " (installed)" : "";
	console.log(`${project.id}${state} - ${project.repository}`);
	if (project.description) {
		console.log(`  ${project.description}`);
	}

	if (project.docs) {
		console.log(`  docs: ${project.docs}`);
	}

	console.log(`  skills (${project.skills.length}):`);
	for (const skill of project.skills) {
		console.log(`    ${skill.name}`);
		if (skill.description) {
			console.log(`      ${skill.description}`);
		}
	}

	console.log(`  packages (${project.packages.length}${packagesComplete ? "" : ", primary only"}):`);
	for (const pkg of project.packages) {
		console.log(`    ${pkg.id} [${pkg.registry}${pkg.primary ? ", primary" : ""}]${pkg.description ? ` - ${pkg.description}` : ""}`);
	}

	console.log(`  install: ${installCommand(project, []) ?? "nothing to install - this project publishes no skills"}`);
}

/** Runs the command. */
async function main() {
	const options = parseArguments(process.argv.slice(2));
	if (options.help) {
		console.log(HELP);
		return;
	}

	const estate = await loadEstate(options);
	if (estate.where) {
		console.log(JSON.stringify(estate.where, null, "\t"));
		return;
	}

	const root = repositoryRoot();
	const installed = installedSources(options.lock ? resolve(options.lock) : join(root, "skills-lock.json"));

	if (options.select.length > 0) {
		const projects = resolveProjects(estate.projects, options.select);
		const plan = projects.map((project) => ({
			project: project.id,
			installed: installed.has(project.repository.toLowerCase()),
			skills: project.skills.map((skill) => skill.name),
			command: installCommand(project, options.agents),
		}));

		if (options.json && !options.install) {
			console.log(JSON.stringify({ origin: estate.origin, plan }, null, "\t"));
			return;
		}

		for (const step of plan) {
			if (!step.command) {
				console.log(`# ${step.project}: publishes no skills, so there is nothing to install`);
				continue;
			}

			console.log(`# ${step.project}: ${step.skills.length} skills${step.installed ? " (already installed; re-running updates them)" : ""}`);
			console.log(step.command);
		}

		if (!options.install) {
			return;
		}

		for (const project of projects.filter((candidate) => candidate.skills.length > 0)) {
			console.log(`\ninstalling ${project.id} into ${root}...`);
			const run = spawnSync("npx", installArguments(project, options.agents), {
				cwd: root,
				stdio: "inherit",
				shell: process.platform === "win32",
			});
			if (run.status !== 0) {
				throw new Error(`the skills CLI exited ${run.status ?? run.signal} while installing ${project.id}.`);
			}
		}

		console.log("\ndone. Commit skills-lock.json so the same set can be restored with `npx skills install`.");
		return;
	}

	if (options.show.length > 0) {
		const projects = resolveProjects(estate.projects, options.show);
		if (options.json) {
			console.log(JSON.stringify({ origin: estate.origin, packagesComplete: estate.packagesComplete, projects }, null, "\t"));
			return;
		}

		projects.forEach((project, index) => {
			if (index > 0) {
				console.log("");
			}

			printProject(project, installed, estate.packagesComplete);
		});
		return;
	}

	if (options.json) {
		console.log(
			JSON.stringify(
				{
					origin: estate.origin,
					packagesComplete: estate.packagesComplete,
					projects: estate.projects.map((project) => ({ ...project, installed: installed.has(project.repository.toLowerCase()) })),
				},
				null,
				"\t",
			),
		);
		return;
	}

	printList(estate, installed);
}

try {
	await main();
} catch (error) {
	console.error(`error: ${error.message}`);
	process.exitCode = 1;
}
