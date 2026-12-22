#!/usr/bin/env python3
"""Regenere donnees_invalides/ a partir de donnees/ : chaque cas = copie complete + UNE faute documentee.
Usage : python tools/generate_invalid_datasets.py   (depuis la racine du depot)"""
import json, os, shutil
SRC, DST = 'donnees', 'donnees_invalides'
FILES = ['nuisibles.csv','protections.csv','vagues.csv','vagues.json','difficulte.json','configuration.json']
def rd(f): return open(os.path.join(SRC,f),encoding='utf-8-sig').read()
def js(f): return json.loads(rd(f))
def dump(o): return json.dumps(o,indent=2,ensure_ascii=False)
def rep(text, a, b):
    assert a in text, a
    return text.replace(a, b, 1)
cases = {}
def case(name, code, desc, **changes): cases[name] = (code, desc, changes)

case('01_id_manquant','ENEMY_ID_MISSING','Le premier nuisible n\'a pas d\'id.', **{'nuisibles.csv': rep(rd('nuisibles.csv'),'\naphid;','\n;')})
case('02_ids_dupliques','DEF_ID_DUP','Deux protections s\'appellent "scarecrow".', **{'protections.csv': rep(rd('protections.csv'),'\nsprinkler;','\nscarecrow;')})
case('03_cout_negatif','DEF_COST_INVALID','Le cout de l\'epouvantail vaut -50.', **{'protections.csv': rep(rd('protections.csv'),';First;50;',';First;-50;')})
case('04_pv_invalides','ENEMY_HP_INVALID','Les PV du puceron valent 0.', **{'nuisibles.csv': rep(rd('nuisibles.csv'),';Ground;12,0;',';Ground;0;')})
case('05_portee_incoherente','DEF_RANGE_INVALID','La portee du desherbant (99) depasse le terrain.', **{'protections.csv': rep(rd('protections.csv'),';4,8;',';99;')})
case('06_reference_inexistante','WAVE_ENEMY_REF','La vague w01 reference "dragon".', **{'vagues.csv': rep(rd('vagues.csv'),'w01;aphid','w01;dragon')})
case('07_vague_vide','WAVE_EMPTY','La vague w10 n\'a plus aucun groupe.', **{'vagues.csv': '\n'.join(l for l in rd('vagues.csv').split('\n') if not l.startswith('w10;'))})
def air_only():
    t=rd('protections.csv'); return t.replace(';true;true;',';true;false;').replace(';false;true;',';false;false;')
case('08_composition_impossible','COMP_AIR_UNBEATABLE','Aucune protection ne peut toucher les volants.', **{'protections.csv': air_only()})
def nokey(): c=js('configuration.json'); del c['settings']['starting_lives']; return dump(c)
case('09_parametre_obligatoire_absent','CFG_MISSING_KEY','Parametre obligatoire starting_lives supprime.', **{'configuration.json': nokey()})
case('10_colonne_manquante','CSV_COLUMN_MISSING','La colonne max_hp est absente de nuisibles.csv.', **{'nuisibles.csv': rep(rd('nuisibles.csv'),';max_hp;',';pv;')})
def badpath(): c=js('configuration.json'); c['terrain']['path'][1]=[3,4]; return dump(c)
case('11_chemin_diagonal','TERRAIN_PATH_DIAGONAL','Un segment du chemin est en diagonale.', **{'configuration.json': badpath()})
def badcurve(): d=js('difficulte.json'); d['curve'][2]['time']=d['curve'][1]['time']; return dump(d)
case('12_courbe_invalide','DIFF_ORDER','Les points de la courbe ne sont pas croissants.', **{'difficulte.json': badcurve()})
case('14_projectile_negatif','DEF_PROJECTILE_SPEED','La vitesse du projectile de la catapulte est negative.', **{'protections.csv': rep(rd('protections.csv'),';proj_pot;5',';proj_pot;-3')})
def lowmax(): c=js('configuration.json'); c['settings']['max_lives']=5; return dump(c)
case('15_vies_max_trop_basses','CFG_MAXLIVES_INVALID','max_lives (5) est inferieur a starting_lives.', **{'configuration.json': lowmax()})
def onekey(): d=js('difficulte.json'); d['curve']=d['curve'][:1]; return dump(d)
case('16_courbe_un_seul_point','DIFF_EMPTY','La courbe de difficulte n\'a qu\'un point.', **{'difficulte.json': onekey()})
def negcurve(): d=js('difficulte.json'); [k.__setitem__('value',-5) for k in d['curve']]; return dump(d)
case('17_courbe_negative','DIFF_MULTIPLIER_INVALID','La courbe donne un niveau negatif : multiplicateurs <= 0.', **{'difficulte.json': negcurve()})
case('13_json_casse','JSON_SYNTAX','vagues.json est syntaxiquement invalide.', **{'vagues.json': rd('vagues.json')[:-3]})

shutil.rmtree(DST, ignore_errors=True); os.makedirs(DST)
readme=['# Jeux de donnees volontairement fautifs','','Chaque dossier = copie complete de `donnees/` avec UNE faute. Le validateur et le build DOIVENT les refuser.',
        'Ils ne sont jamais utilises par le jeu : seuls les tests et `-gardenFightDataDir` les lisent.','','| Cas | Code attendu | Faute |','|---|---|---|']
for n,(code,desc,ch) in cases.items():
    d=os.path.join(DST,n); os.makedirs(d)
    for f in FILES:
        open(os.path.join(d,f),'w',encoding='utf-8',newline='').write(ch.get(f, rd(f)))
    open(os.path.join(d,'ATTENDU.txt'),'w',encoding='utf-8').write('CODE:%s\n%s\n'%(code,desc))
    readme.append('| %s | `%s` | %s |'%(n,code,desc))
open(os.path.join(DST,'README.md'),'w',encoding='utf-8').write('\n'.join(readme)+'\n')
print(len(cases),'cas generes')
